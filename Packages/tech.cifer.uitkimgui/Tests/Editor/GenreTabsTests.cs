using NUnit.Framework;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class GenreTabsTests
    {
        private const string GenreClass = "uitkimgui-tabs__genre";

        private GenreTabs tabs;
        private UIGenre genre;

        [SetUp]
        public void SetUp()
        {
            tabs = new GenreTabs();
            // 窓は UIRoot を通さずに作るので、ジャンルの UIRoot は要らない
            genre = new UIGenre(null, "Camera");
            tabs.Add(genre);
        }

        [TearDown]
        public void TearDown()
        {
            tabs.Dispose();
        }

        [Test]
        public void GenreWithoutWindowHasButton()
        {
            Assert.IsNotNull(tabs.Root.Q(className: GenreClass), "窓のないジャンルのボタンがない");
        }

        [Test]
        public void AddingWindowDoesNotOpenList()
        {
            using var window = new UIWindow("Camera", "Exposure", 0);

            tabs.Add(genre, window);

            Assert.AreEqual(DisplayStyle.None, tabs.Root.Q("windows").style.display.value, "起動時に一覧が開いている");
        }

        [Test]
        public void DisposingLastWindowKeepsGenre()
        {
            var window = new UIWindow("Camera", "Exposure", 0);
            tabs.Add(genre, window);

            window.Dispose();

            Assert.IsNotNull(tabs.Root.Q(className: GenreClass), "ジャンルのボタンが消えた");
        }

        [Test]
        public void DisposingGenreRemovesButtonAndClosesList()
        {
            tabs.ToggleSelection(genre);

            genre.Dispose();

            Assert.IsNull(tabs.Root.Q(className: GenreClass), "破棄したジャンルのボタンが残る");
            Assert.AreEqual(DisplayStyle.None, tabs.Root.Q("windows").style.display.value, "破棄したジャンルの一覧が開いたまま");
        }
    }
}
