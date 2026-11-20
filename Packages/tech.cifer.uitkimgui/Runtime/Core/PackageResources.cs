using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal static class PackageResources
    {
        private const string ResourcesRoot = "UitkImgui/";

        internal static VisualElement InstantiateElement(string resourceName, string rootElementName)
        {
            var tree = Load<VisualTreeAsset>(resourceName);
            var element = tree.Instantiate().Q<VisualElement>(rootElementName);
            element.RemoveFromHierarchy();
            return element;
        }

        internal static T Load<T>(string resourceName) where T : UnityEngine.Object
        {
            var asset = Resources.Load<T>(ResourcesRoot + resourceName);
            if (asset == null)
            {
                throw new InvalidOperationException($"UitkImgui のリソースが見つからない: Resources/{ResourcesRoot}{resourceName}");
            }
            return asset;
        }
    }
}
