using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class UIRuntimeTests
    {
        [TearDown]
        public void TearDown()
        {
            // UI.AddWindow が作った DontDestroyOnLoad の GameObject を、次のテストへ持ち越さない
            var document = Object.FindAnyObjectByType<UIDocument>();
            if (document != null)
            {
                Object.Destroy(document.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator AddWindow_はレイアウトされたウィンドウを作る()
        {
            var window = UI.AddWindow("Smoke", "Window");
            window.AddLabel("日本語のラベル");
            window.AddSlider("Value", 0f, 1f, 0.5f);

            yield return null;
            yield return null;

            Assert.AreEqual(280f, window.Root.layout.width, "ウィンドウがレイアウトされていない");
            var panelSettings = Object.FindAnyObjectByType<UIDocument>().panelSettings;
            Assert.IsNotNull(panelSettings.textSettings.defaultFontAsset, "既定のフォントが設定されていない");
        }
    }
}
