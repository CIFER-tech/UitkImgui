using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal sealed class UIRoot : MonoBehaviour
    {
        private static readonly string[] PopupStyleSheetNames = { "UitkImgui.Tokens", "UitkImgui.Scroller", "UitkImgui.Popup" };

        private readonly Dictionary<string, UIWindow> windowsByKey = new();
        private VisualElement windowLayer;
        // 破棄した窓を同じ名前で作り直したとき、元の位置に出すため、破棄しても残す
        private readonly Dictionary<string, int> cascadeIndexesByKey = new();
        private GenreTabs genreTabs;
        private WindowStateStore stateStore;
        private VisualElement documentRoot;
        private readonly List<(VisualElement PanelRoot, StyleSheet StyleSheet)> addedPopupStyleSheets = new();

        // 破棄される前の UIRoot と、作り直した UIRoot が重なっても、共有のアクションを無効にしてしまわないよう、数える
        private static int enabledRootCount;

        private IDisposable visibilitySubscription;

        internal StatusBar StatusBar { get; private set; }

        private void OnEnable()
        {
            if (enabledRootCount++ == 0)
            {
                UI.EnableActions();
            }
        }

        private void Update()
        {
            // Initialize が途中で失敗した UIRoot は、Destroy がフレームの終わりまで効かず、その間の Update には、StatusBar がまだない
            if (StatusBar == null)
            {
                return;
            }

            StatusBar.Tick(DateTime.Now, Time.realtimeSinceStartupAsDouble, Time.unscaledDeltaTime);
            stateStore?.Tick(Time.realtimeSinceStartupAsDouble);
        }

        private void OnDisable()
        {
            if (--enabledRootCount == 0)
            {
                UI.DisableActions();
            }
        }

        // モバイルでは、バックグラウンドへ移ったあとに終了させられ、OnDestroy が呼ばれないことがある
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                stateStore?.SaveIfChanged();
            }
        }

        private void OnDestroy()
        {
            StopApplyingVisibility();
            // Dispose が windowsByKey から自分を外すので、写しを回す
            foreach (var window in new List<UIWindow>(windowsByKey.Values))
            {
                window.Dispose();
            }
            windowsByKey.Clear();
            stateStore?.Dispose();
            StatusBar?.Dispose();
            RemovePopupStyleSheets();
        }

        internal void Initialize(VisualElement documentRoot)
        {
            this.documentRoot = documentRoot;
            documentRoot.pickingMode = PickingMode.Ignore;
            // 窓だけでなく、帯やジャンルのボタンも含むルートを隠す。窓の位置や値は、そのまま残る
            visibilitySubscription = UI.IsVisible.Subscribe(ApplyVisibility);
            // 窓の USS が変数を使うので、PanelSettings のテーマが UitkImgui.tss でなくても、変数が届くようにする。
            // 「UitkImgui」だけだと、同じ名前のテーマ (.tss) と区別できないので、USS には Window を付けてある
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui.Tokens"));
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui.Window"));
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui.Controls"));
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui.StatusBar"));
            documentRoot.AddToClassList(AnchoredOverlay.DocumentClass);

            AddPopupStyleSheets();

            windowLayer = new VisualElement { name = "window-layer", pickingMode = PickingMode.Ignore };
            windowLayer.AddToClassList("uitkimgui-window-layer");
            windowLayer.RegisterCallback<GeometryChangedEvent>(_ => ApplyWindowBounds());
            documentRoot.Add(windowLayer);

            StatusBar = new StatusBar();
            documentRoot.Add(StatusBar.Root);

            genreTabs = new GenreTabs();
            documentRoot.Add(genreTabs.Root);

            var stateFilePath = Path.Combine(Application.persistentDataPath, "UitkImgui", "windows.json");
            stateStore = new WindowStateStore(stateFilePath, TimeSpan.FromSeconds(0.5));
        }

        private void ApplyVisibility(bool isVisible)
        {
            documentRoot.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
            if (isVisible)
            {
                return;
            }
            // 隠れた欄にフォーカスが残ると、キー入力が届き続ける。PanelSettings を共有する別のドキュメントの欄は、外さない
            var focused = documentRoot.panel?.focusController?.focusedElement as VisualElement;
            if (focused != null && documentRoot.Contains(focused))
            {
                focused.Blur();
            }
        }

        // ドロップダウンの一覧は、ドキュメントの外 (パネルの直下) に出るので、テーマが UitkImgui.tss でなくても届くよう、パネルへ足す
        private void AddPopupStyleSheets()
        {
            if (documentRoot.panel != null)
            {
                AddStyleSheets(documentRoot.panel.visualTree);
                return;
            }
            documentRoot.RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
        }

        private void OnAttachToPanel(AttachToPanelEvent attachEvent)
        {
            AddStyleSheets(attachEvent.destinationPanel.visualTree);
        }

        private void AddStyleSheets(VisualElement panelRoot)
        {
            foreach (var name in PopupStyleSheetNames)
            {
                var styleSheet = PackageResources.Load<StyleSheet>(name);
                if (panelRoot.styleSheets.Contains(styleSheet))
                {
                    continue;
                }
                panelRoot.styleSheets.Add(styleSheet);
                addedPopupStyleSheets.Add((panelRoot, styleSheet));
            }
        }

        // 自分が足したものだけを外し、UIRoot がなくなったあとに、ほかの UI を塗り替え続けないようにする
        private void RemovePopupStyleSheets()
        {
            documentRoot?.UnregisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            foreach (var (panelRoot, styleSheet) in addedPopupStyleSheets)
            {
                panelRoot.styleSheets.Remove(styleSheet);
            }
            addedPopupStyleSheets.Clear();
        }

        private void ApplyWindowBounds()
        {
            foreach (var window in windowsByKey.Values)
            {
                window.ApplyBounds();
            }
        }

        internal static void ResetEnabledRootCount()
        {
            enabledRootCount = 0;
        }

        // EditMode では OnDestroy が呼ばれないので、テストからも呼べるようにしてある
        internal void StopApplyingVisibility()
        {
            visibilitySubscription?.Dispose();
            visibilitySubscription = null;
        }

        internal bool IsEditingText()
        {
            var focused = documentRoot?.panel?.focusController?.focusedElement as VisualElement;
            for (var element = focused; element != null; element = element.parent)
            {
                if (IsTextInput(element))
                {
                    return true;
                }
            }
            return false;
        }

        // Button や Label も ITextEdition だが、読み取り専用。TextField などの入力欄は、フォーカスを欄の要素が持つので、基底の型で見分ける
        private static bool IsTextInput(VisualElement element)
        {
            if (element is ITextEdition { isReadOnly: false })
            {
                return true;
            }
            for (var type = element.GetType(); type != null; type = type.BaseType)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(TextInputBaseField<>))
                {
                    // 読み取り専用の欄は、入力できないので、入力中とは見なさない。内側の入力の要素が、読み取り専用かを持つ
                    foreach (var inner in element.Query<VisualElement>().Build())
                    {
                        if (inner is ITextEdition edition)
                        {
                            return !edition.isReadOnly;
                        }
                    }
                    return true;
                }
            }
            return false;
        }

        internal UIWindow AddWindow(string genreName, string windowName)
        {
            return AddWindow(genreName, windowName, null, true);
        }

        // defaultSize と isVisible は、保存した状態がないときだけ効く。保存した状態は、あとの Attach が戻す
        internal UIWindow AddWindow(string genreName, string windowName, Vector2? defaultSize, bool isVisible)
        {
            var key = UIWindow.MakeKey(genreName, windowName);
            if (windowsByKey.TryGetValue(key, out var existing))
            {
                return existing;
            }

            if (!cascadeIndexesByKey.TryGetValue(key, out var cascadeIndex))
            {
                cascadeIndex = cascadeIndexesByKey.Count;
                cascadeIndexesByKey.Add(key, cascadeIndex);
            }

            var window = new UIWindow(genreName, windowName, cascadeIndex);
            windowLayer.Add(window.Root);
            if (defaultSize.HasValue)
            {
                window.SetDefaults(defaultSize.Value, isVisible);
            }
            // 破棄された窓を、同じ名前でもう一度作れるよう、一覧から外す
            window.Disposed += disposed => windowsByKey.Remove(disposed.Key);
            stateStore.Attach(window);
            genreTabs.Add(window);
            windowsByKey.Add(key, window);
            return window;
        }
    }
}
