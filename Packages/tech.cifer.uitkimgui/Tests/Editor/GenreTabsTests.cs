using System.Linq;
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
            genre = new UIGenre(null, "Camera", UI.DefaultOrder);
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
        public void GenresAreSortedByOrderThenCreation()
        {
            tabs.Add(new UIGenre(null, "Bottom", byte.MaxValue));
            tabs.Add(new UIGenre(null, "Light", UI.DefaultOrder));
            tabs.Add(new UIGenre(null, "Top", 0));

            CollectionAssert.AreEqual(new[] { "Top", "Camera", "Light", "Bottom" }, GenreNames());
        }

        [Test]
        public void ChangingGenreOrderResorts()
        {
            tabs.Add(new UIGenre(null, "Light", UI.DefaultOrder));

            genre.Order.Value = byte.MaxValue;

            CollectionAssert.AreEqual(new[] { "Light", "Camera" }, GenreNames());
        }

        [Test]
        public void WindowsAreSortedByOrderThenCreation()
        {
            using var first = new UIWindow("Camera", "First", 0);
            using var second = new UIWindow("Camera", "Second", 1);
            using var top = new UIWindow("Camera", "Top", 2);
            top.Order.Value = 0;

            tabs.Add(genre, first);
            tabs.Add(genre, second);
            tabs.Add(genre, top);

            CollectionAssert.AreEqual(new[] { "Top", "First", "Second" }, WindowNames());
        }

        [Test]
        public void RestoringWindowOrderReturnsToCreationOrder()
        {
            using var first = new UIWindow("Camera", "First", 0);
            using var second = new UIWindow("Camera", "Second", 1);
            tabs.Add(genre, first);
            tabs.Add(genre, second);

            first.Order.Value = byte.MaxValue;
            CollectionAssert.AreEqual(new[] { "Second", "First" }, WindowNames(), "後ろへ移らない");
            first.Order.Value = UI.DefaultOrder;

            CollectionAssert.AreEqual(new[] { "First", "Second" }, WindowNames(), "作った順に戻らない");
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

        private string[] GenreNames()
        {
            return tabs.Root.Query<Label>(className: "uitkimgui-tabs__genre-label").ToList().Select(label => label.text).ToArray();
        }

        private string[] WindowNames()
        {
            return tabs.Root.Query<Button>(className: "uitkimgui-tabs__window-button").ToList().Select(button => button.text).ToArray();
        }
    }
}
