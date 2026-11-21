using R3;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public static class UI
    {
        private static UIRoot root;

        static UI()
        {
            ToggleAction.performed += OnTogglePerformed;
        }

        // 最初の AddWindow より前に設定したときだけ反映される
        public static PanelSettings PanelSettings { get; set; }

        // UI の作成より前に触っても、PanelSettings の指定を取りこぼさないよう、UIRoot とは別に持つ
        public static ReactiveProperty<bool> IsVisible { get; } = new(true);

        // 既定は Tab。ApplyBindingOverride や AddBinding で、割り当てを変えられる
        public static InputAction ToggleAction { get; } = new("UitkImgui.Toggle", InputActionType.Button, "<Keyboard>/tab");

        public static UIWindow AddWindow(string genreName, string windowName)
        {
            return GetRoot().AddWindow(genreName, windowName);
        }

        private static void OnTogglePerformed(InputAction.CallbackContext context)
        {
            // Tab は UI Toolkit のフォーカス移動にも使われ、文字のキーに割り当てたときは入力と重なるので、文字の入力中は切り替えない
            if (root != null && root.IsEditingText())
            {
                return;
            }
            IsVisible.Value = !IsVisible.Value;
        }

        private static UIRoot GetRoot()
        {
            if (root == null)
            {
                root = CreateRoot();
            }
            return root;
        }

        private static UIRoot CreateRoot()
        {
            var rootObject = new GameObject("UitkImgui");
            rootObject.SetActive(false);
            Object.DontDestroyOnLoad(rootObject);
            UIRoot newRoot;

            // 失敗した状態で残すと、次の AddWindow がもう 1 つ作ってしまう
            try
            {
                // UIDocument は OnEnable で UI を組むので、panelSettings を入れてから有効にする
                var document = rootObject.AddComponent<UIDocument>();
                document.panelSettings = PanelSettings != null ? PanelSettings : PackageResources.Load<PanelSettings>("PanelSettings");
                newRoot = rootObject.AddComponent<UIRoot>();
                rootObject.SetActive(true);
                newRoot.Initialize(document.rootVisualElement);
            }
            catch
            {
                Object.Destroy(rootObject);
                throw;
            }
            return newRoot;
        }
    }
}
