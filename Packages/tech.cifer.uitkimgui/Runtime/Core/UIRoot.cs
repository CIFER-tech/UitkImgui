using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal sealed class UIRoot : MonoBehaviour
    {
        private readonly Dictionary<string, UIWindow> windowsByKey = new();
        private VisualElement windowLayer;
        private GenreTabs genreTabs;

        private void OnDestroy()
        {
            foreach (var window in windowsByKey.Values)
            {
                window.Dispose();
            }
            windowsByKey.Clear();
        }

        internal void Initialize(VisualElement documentRoot)
        {
            documentRoot.pickingMode = PickingMode.Ignore;
            documentRoot.styleSheets.Add(PackageResources.Load<StyleSheet>("UitkImgui"));

            windowLayer = new VisualElement { name = "window-layer", pickingMode = PickingMode.Ignore };
            windowLayer.AddToClassList("uitkimgui-window-layer");
            documentRoot.Add(windowLayer);

            genreTabs = new GenreTabs();
            documentRoot.Add(genreTabs.Root);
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
            genreTabs.Add(window);
            windowsByKey.Add(key, window);
            return window;
        }
    }
}
