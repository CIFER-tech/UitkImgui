using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal sealed class UIRoot : MonoBehaviour
    {
        private readonly Dictionary<string, UIWindow> windowsByKey = new();
        private VisualElement windowLayer;
        private GenreTabs genreTabs;
        private WindowStateStore stateStore;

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
        }

        internal void Initialize(VisualElement documentRoot)
        {
            documentRoot.pickingMode = PickingMode.Ignore;
            // 窓の USS が変数を使うので、PanelSettings のテーマが UitkImgui.tss でなくても、変数が届くようにする。
            // 「UitkImgui」だけだと、同じ名前のテーマ (.tss) と区別できないので、USS には Window を付けてある
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui.Tokens"));
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui.Window"));
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui.Controls"));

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
