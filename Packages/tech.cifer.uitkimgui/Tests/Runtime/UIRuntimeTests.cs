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
            var document = Object.FindAnyObjectByType<UIDocument>();
            var panelRoot = document.rootVisualElement.panel.visualTree;
            Assert.IsTrue(
                panelRoot.styleSheets.Contains(PackageResources.Load<StyleSheet>("UitkImgui.Popup")),
                "ドロップダウンの一覧のスタイルが、パネルに足されていない");
            var panelSettings = document.panelSettings;
            Assert.IsNotNull(panelSettings.textSettings.defaultFontAsset, "既定のフォントが設定されていない");
        }

        [UnityTest]
        public IEnumerator Log_は行を足し続けても_末尾までスクロールする()
        {
            var window = UI.AddWindow("Smoke", "Log");
            var log = window.AddLog(100);
            yield return null;
            yield return null;

            for (var i = 0; i < 60; i++)
            {
                log.Add("line " + i);
                yield return null;
            }
            yield return null;

            var scroll = log.Root.Q<ScrollView>("scroll");
            var bottomOffset = scroll.contentContainer.layout.height - scroll.contentViewport.layout.height;
            Assert.Greater(bottomOffset, 0f, "行が表示領域に収まっていて、スクロールの検証にならない");
            Assert.AreEqual(bottomOffset, scroll.scrollOffset.y, 1f, "最新の行まで、スクロールが届いていない");
        }

        [UnityTest]
        public IEnumerator ジャンルのボタンは_回した文字の長さに合わせた高さになる()
        {
            var window = UI.AddWindow("LongGenreName", "Window");
            yield return null;
            yield return null;
            yield return null;

            var document = Object.FindAnyObjectByType<UIDocument>();
            var genreButton = document.rootVisualElement.Q<VisualElement>(className: "uitkimgui-tabs__genre");
            Assert.Greater(genreButton.layout.height, 60f, "ジャンルのボタンが、文字の長さに合わせて伸びていない");
            Assert.GreaterOrEqual(window.Root.worldBound.y, document.rootVisualElement.Q("status-bar").layout.height, "窓が上の帯に重なっている");
        }
    }
}
