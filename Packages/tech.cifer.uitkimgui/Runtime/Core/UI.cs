using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public static class UI
    {
        private static UIRoot root;

        // 最初の AddWindow か StatusBar より前に設定したときだけ反映される
        public static PanelSettings PanelSettings { get; set; }

        // 上の帯。最初に使われたときに、UI を作る
        public static StatusBar StatusBar => GetRoot().StatusBar;

        public static UIWindow AddWindow(string genreName, string windowName)
        {
            return GetRoot().AddWindow(genreName, windowName);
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
