using R3;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public static class UI
    {
        // 2023.2 より前は、ホイール 1 目盛りで動く量が小さく、同じ値では遅い
#if UNITY_2023_2_OR_NEWER
        private const float DefaultMouseWheelScrollSize = 9f;
#else
        private const float DefaultMouseWheelScrollSize = 90f;
#endif

        private static UIRoot root;

        // 最初の AddWindow か StatusBar より前に設定したときだけ反映される
        public static PanelSettings PanelSettings { get; set; }

        public static StatusBar StatusBar => GetRoot().StatusBar;

        // UIRoot を作る前に設定した値を、作ったときに反映するため、UIRoot とは別に持つ
        public static ReactiveProperty<bool> IsVisible { get; } = new(true);

        // 窓、ジャンルのボタンの列、Log のすべてに効く
        public static ReactiveProperty<float> MouseWheelScrollSize { get; } = new(DefaultMouseWheelScrollSize);

        // 割り当てを Project Settings で変えられるよう、project-wide actions から引く。有効・無効は Input System に任せる。なければ null
        public static InputAction ToggleAction => FindAction(InputActionNames.ToggleVisibility);

        // AnimationCurve の編集パネルの拡大縮小。上向きが拡大。値の大きさは、環境で違うので、向きだけを使う。
        // 割り当て先は、Vector2 (スクロール) か、float (キーやトリガ) の操作
        public static InputAction CurveZoomAction => FindAction(InputActionNames.CurveZoom);

        // AnimationCurve の編集パネルの移動。押している間、ポインタの動きに合わせて動く
        public static InputAction CurvePanAction => FindAction(InputActionNames.CurvePan);

        public static UIWindow AddWindow(string genreName, string windowName)
        {
            return GetRoot().AddWindow(genreName, windowName);
        }

        // defaultSize と isVisible は、保存した状態がないときだけ効く
        public static UIWindow AddWindow(string genreName, string windowName, Vector2 defaultSize, bool isVisible = true)
        {
            return GetRoot().AddWindow(genreName, windowName, defaultSize, isVisible);
        }

        private static UIRoot GetRoot()
        {
            if (root == null)
            {
                root = CreateRoot();
            }
            return root;
        }

        // Enter Play Mode Options で、domain reload を止めていると、前の再生の状態が残る
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            root = null;
            IsVisible.Value = true;
            MouseWheelScrollSize.Value = DefaultMouseWheelScrollSize;
        }

        private static InputAction FindAction(string actionName)
        {
            var projectActions = InputSystem.actions;
            return projectActions != null ? projectActions.FindActionMap(InputActionNames.ActionMap)?.FindAction(actionName) : null;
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
