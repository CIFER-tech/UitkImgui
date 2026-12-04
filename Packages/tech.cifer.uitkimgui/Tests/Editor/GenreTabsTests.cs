using NUnit.Framework;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class GenreTabsTests
    {
        private const string GenreClass = "uitkimgui-tabs__genre";

        [Test]
        public void DisposingLastWindowRemovesGenre()
        {
            var tabs = new GenreTabs();
            var window = new UIWindow("Camera", "Exposure", 0);
            tabs.Add(window);

            window.Dispose();

            Assert.IsNull(tabs.Root.Q(className: GenreClass), "空のジャンルのボタンが残る");
            Assert.AreEqual(DisplayStyle.None, tabs.Root.Q("windows").style.display.value, "空の一覧が開いたまま");
        }

        [Test]
        public void RecreatingOnlyGenreDoesNotOpenList()
        {
            var tabs = new GenreTabs();
            var first = new UIWindow("Camera", "Exposure", 0);
            tabs.Add(first);
            first.Dispose();
            using var second = new UIWindow("Camera", "Exposure", 0);

            tabs.Add(second);

            Assert.AreEqual(DisplayStyle.None, tabs.Root.Q("windows").style.display.value, "作り直しで一覧が勝手に開いた");
        }

        [Test]
        public void DisposingOneOfTwoWindowsKeepsGenre()
        {
            var tabs = new GenreTabs();
            var first = new UIWindow("Camera", "Exposure", 0);
            using var second = new UIWindow("Camera", "Focus", 1);
            tabs.Add(first);
            tabs.Add(second);

            first.Dispose();

            Assert.IsNotNull(tabs.Root.Q(className: GenreClass), "窓が残るジャンルのボタンが消えた");
        }
    }
}
