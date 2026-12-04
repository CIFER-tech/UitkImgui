using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class UIWindowChildTests
    {
        private UIWindow parent;

        [SetUp]
        public void SetUp()
        {
            parent = new UIWindow("Camera", "Exposure", 0);
        }

        [TearDown]
        public void TearDown()
        {
            parent.Dispose();
        }

        [Test]
        public void ChildKeyDiffersFromParentKey()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));

            Assert.AreNotEqual(parent.Key, child.Key);
            Assert.AreEqual(parent.GenreName, child.GenreName);
        }

        [Test]
        public void AddingChildWithSameNameReturnsExistingChild()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));

            Assert.AreSame(child, parent.AddChildWindow("Detail", new Vector2(200f, 100f)), "同じ名前の子窓が 2 つできた");
        }

        [Test]
        public void ChildIsHiddenWhileParentIsHidden()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));

            parent.IsVisible.Value = false;
            Assert.AreEqual(DisplayStyle.None, child.Root.style.display.value);

            parent.IsVisible.Value = true;
            Assert.AreEqual(DisplayStyle.Flex, child.Root.style.display.value);
        }

        [Test]
        public void ChildStaysHiddenWhenParentIsShownAgain()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            child.IsVisible.Value = false;

            parent.IsVisible.Value = false;
            parent.IsVisible.Value = true;

            Assert.AreEqual(DisplayStyle.None, child.Root.style.display.value);
        }

        [Test]
        public void ChildFollowsParentWhenBoundsChange()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f), new Vector2(10f, 20f));

            parent.SetBounds(new Rect(100f, 50f, 300f, 200f));

            // 親の右上 (100 + 300, 50) から、(10, 20) ずれた所
            Assert.AreEqual(410f, child.Root.style.left.value.value);
            Assert.AreEqual(70f, child.Root.style.top.value.value);
        }

        [Test]
        public void BringingParentToFrontKeepsChildAboveIt()
        {
            var layer = new VisualElement();
            layer.Add(parent.Root);
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var other = new VisualElement();
            layer.Add(other);

            parent.BringToFront();

            Assert.Less(layer.IndexOf(other), layer.IndexOf(parent.Root), "親が前面に出ていない");
            Assert.Less(layer.IndexOf(parent.Root), layer.IndexOf(child.Root), "子窓が親より前にない");
        }

        [Test]
        public void DisposingChildDoesNotDisposeParent()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var isParentDisposed = false;
            parent.Disposed += _ => isParentDisposed = true;

            child.Dispose();

            Assert.IsFalse(isParentDisposed);
        }

        [Test]
        public void DisposingParentDisposesChildren()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var isChildDisposed = false;
            child.Disposed += _ => isChildDisposed = true;

            parent.Dispose();

            Assert.IsTrue(isChildDisposed);
        }

        [Test]
        public void DisposeRaisesDisposedOnce()
        {
            var count = 0;
            parent.Disposed += _ => count++;

            parent.Dispose();
            parent.Dispose();

            Assert.AreEqual(1, count);
        }

        [Test]
        public void SetDefaultsAppliesSizeAndVisibility()
        {
            parent.SetDefaults(new Vector2(300f, 150f), false);

            Assert.AreEqual(new Vector2(300f, 150f), parent.Bounds.size);
            Assert.IsFalse(parent.IsVisible.Value);
        }

        [Test]
        public void SetDefaultsClampsSizeBelowMinimum()
        {
            parent.SetDefaults(new Vector2(1f, 1f), true);

            Assert.AreEqual(new Vector2(120f, 60f), parent.Bounds.size);
        }
    }
}
