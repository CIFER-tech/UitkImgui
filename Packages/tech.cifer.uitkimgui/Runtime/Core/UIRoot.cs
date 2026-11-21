using System;
using System.Collections.Generic;
using System.IO;
using R3;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal sealed class UIRoot : MonoBehaviour
    {
        private readonly Dictionary<string, UIWindow> windowsByKey = new();
        private VisualElement windowLayer;
        private GenreTabs genreTabs;
        private WindowStateStore stateStore;

        // 破棄される前の UIRoot と、作り直した UIRoot が重なっても、共有のアクションを無効にしてしまわないよう、数える
        private static int enabledRootCount;

        private VisualElement documentRoot;
        private IDisposable visibilitySubscription;

        private void OnEnable()
        {
            if (enabledRootCount++ == 0)
            {
                UI.ToggleAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (--enabledRootCount == 0)
            {
                UI.ToggleAction.Disable();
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
            visibilitySubscription?.Dispose();
            foreach (var window in windowsByKey.Values)
            {
                window.Dispose();
            }
            windowsByKey.Clear();
            stateStore?.Dispose();
        }

        internal void Initialize(VisualElement documentRoot)
        {
            this.documentRoot = documentRoot;
            documentRoot.pickingMode = PickingMode.Ignore;
            // 窓だけでなく、帯やジャンルのボタンも含むルートを隠す。窓の位置や値は、そのまま残る
            visibilitySubscription = UI.IsVisible.Subscribe(
                isVisible => documentRoot.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None);
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui"));

            windowLayer = new VisualElement { name = "window-layer", pickingMode = PickingMode.Ignore };
            windowLayer.AddToClassList("uitkimgui-window-layer");
            windowLayer.RegisterCallback<GeometryChangedEvent>(_ => ApplyWindowBounds());
            documentRoot.Add(windowLayer);

            genreTabs = new GenreTabs();
            documentRoot.Add(genreTabs.Root);

            var stateFilePath = Path.Combine(Application.persistentDataPath, "UitkImgui", "windows.json");
            stateStore = new WindowStateStore(stateFilePath, TimeSpan.FromSeconds(0.5));
        }

        private void ApplyWindowBounds()
        {
            foreach (var window in windowsByKey.Values)
            {
                window.ApplyBounds();
            }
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
                    return true;
                }
            }
            return false;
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
