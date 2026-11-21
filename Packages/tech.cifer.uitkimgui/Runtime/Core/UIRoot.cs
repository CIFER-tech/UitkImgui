using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal sealed class UIRoot : MonoBehaviour
    {
        private static readonly string[] PopupStyleSheetNames = { "UitkImgui.Tokens", "UitkImgui.Scroller", "UitkImgui.Popup" };

        private readonly Dictionary<string, UIWindow> windowsByKey = new();
        private VisualElement windowLayer;
        private GenreTabs genreTabs;
        private WindowStateStore stateStore;
        private VisualElement documentRoot;
        private readonly List<(VisualElement PanelRoot, StyleSheet StyleSheet)> addedPopupStyleSheets = new();

        internal StatusBar StatusBar { get; private set; }

        private void Update()
        {
            StatusBar.Tick(DateTime.Now, Time.realtimeSinceStartupAsDouble, Time.unscaledDeltaTime);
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
            foreach (var window in windowsByKey.Values)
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
            // 窓の USS が変数を使うので、PanelSettings のテーマが UitkImgui.tss でなくても、変数が届くようにする。
            // 「UitkImgui」だけだと、同じ名前のテーマ (.tss) と区別できないので、USS には Window を付けてある
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui.Tokens"));
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui.Window"));
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui.Controls"));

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

        internal UIWindow AddWindow(string genreName, string windowName)
        {
            var key = UIWindow.MakeKey(genreName, windowName);
            if (windowsByKey.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var window = new UIWindow(genreName, windowName, windowsByKey.Count);
            windowLayer.Add(window.Root);
            stateStore.Attach(window);
            genreTabs.Add(window);
            windowsByKey.Add(key, window);
            return window;
        }
    }
}
