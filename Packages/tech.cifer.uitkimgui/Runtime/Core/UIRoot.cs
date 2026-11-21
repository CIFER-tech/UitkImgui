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

        internal ReactiveProperty<bool> IsVisible { get; } = new(true);
        internal InputAction ToggleAction { get; } = new("UitkImgui.Toggle", InputActionType.Button, "<Keyboard>/tab");

        private void OnEnable()
        {
            ToggleAction.performed += OnTogglePerformed;
            ToggleAction.Enable();
        }

        private void OnDisable()
        {
            ToggleAction.Disable();
            ToggleAction.performed -= OnTogglePerformed;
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
            ToggleAction.Dispose();
            IsVisible.Dispose();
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
            // 隠すのは、窓、帯、ジャンルのボタンをまとめて含むルート。窓の位置や値は、そのまま残る
            IsVisible.Subscribe(isVisible => documentRoot.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None);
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

        private void OnTogglePerformed(InputAction.CallbackContext context)
        {
            IsVisible.Value = !IsVisible.Value;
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
