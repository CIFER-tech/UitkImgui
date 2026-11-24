using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class UIWindowTests
    {
        private UIWindow window;

        [SetUp]
        public void SetUp()
        {
            window = new UIWindow("Camera", "Exposure", 0);
        }

        [TearDown]
        public void TearDown()
        {
            window.Dispose();
        }

        [Test]
        public void KeyDistinguishesWindowsEvenWithSlashInNames()
        {
            using var first = new UIWindow("a/b", "c", 0);
            using var second = new UIWindow("a", "b/c", 0);

            Assert.AreNotEqual(first.Key, second.Key);
        }

        [Test]
        public void SetBoundsClampsSizeBelowMinimum()
        {
            window.SetBounds(new Rect(10f, 20f, 1f, 1f));

            Assert.AreEqual(new Rect(10f, 20f, 120f, 60f), window.Bounds);
        }

        [Test]
        public void IsVisibleFalseHidesWindow()
        {
            window.IsVisible.Value = false;

            Assert.AreEqual(DisplayStyle.None, window.Root.style.display.value);
        }
    }
}
