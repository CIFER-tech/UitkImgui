using System;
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

        private static AnchoredOverlay AddOverlayTo(UIWindow window)
        {
            var home = new VisualElement();
            var anchor = new VisualElement();
            var overlayElement = new VisualElement();
            home.Add(anchor);
            home.Add(overlayElement);
            window.Content.Add(home);
            return new AnchoredOverlay(overlayElement, anchor, home);
        }

        [Test]
        public void ChildKeyDiffersFromParentKey()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));

            Assert.AreNotEqual(parent.Key, child.Key, "子窓の Key が親と同じ");
            Assert.AreEqual(parent.GenreName, child.GenreName, "子窓のジャンルが親と違う");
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
            Assert.AreEqual(DisplayStyle.None, child.Root.style.display.value, "親を隠しても子窓が見える");

            parent.IsVisible.Value = true;
            Assert.AreEqual(DisplayStyle.Flex, child.Root.style.display.value, "親を表示しても子窓が戻らない");
        }

        [Test]
        public void ChildStaysHiddenWhenParentIsShownAgain()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            child.IsVisible.Value = false;

            parent.IsVisible.Value = false;
            parent.IsVisible.Value = true;

            Assert.AreEqual(DisplayStyle.None, child.Root.style.display.value, "隠した子窓が、親の再表示で現れた");
        }

        [Test]
        public void ChildFollowsParentWhenBoundsChange()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f), new Vector2(10f, 20f));

            parent.SetBounds(new Rect(100f, 50f, 300f, 200f));

            // 親の右上 (100 + 300, 50) から、(10, 20) ずれた所
            Assert.AreEqual(410f, child.Root.style.left.value.value, "子窓の左端が親に付いてこない");
            Assert.AreEqual(70f, child.Root.style.top.value.value, "子窓の上端が親に付いてこない");
        }

        [Test]
        public void MovingGrandchildMovesParentAndChildToo()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f), new Vector2(10f, 20f));
            var grandchild = child.AddChildWindow("Deeper", new Vector2(100f, 50f), new Vector2(5f, 5f));
            var parentLeft = parent.Root.style.left.value.value;
            var childLeft = child.Root.style.left.value.value;
            var grandchildLeft = grandchild.Root.style.left.value.value;

            grandchild.Move(new Vector2(30f, 0f));

            Assert.AreEqual(parentLeft + 30f, parent.Root.style.left.value.value, "親が付いてこない");
            Assert.AreEqual(childLeft + 30f, child.Root.style.left.value.value, "子が付いてこない");
            Assert.AreEqual(grandchildLeft + 30f, grandchild.Root.style.left.value.value, "孫が動かない");
        }

        [Test]
        public void MovingChildMovesParentToo()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f), new Vector2(10f, 20f));
            var parentLeft = parent.Root.style.left.value.value;

            child.Move(new Vector2(30f, 0f));

            Assert.AreEqual(parentLeft + 30f, parent.Root.style.left.value.value, "親が付いてこない");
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
        public void BringingChildToFrontBringsParentWithIt()
        {
            var layer = new VisualElement();
            layer.Add(parent.Root);
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var other = new VisualElement();
            layer.Add(other);

            child.BringToFront();

            Assert.Less(layer.IndexOf(other), layer.IndexOf(parent.Root), "親が他の窓の下に残る");
            Assert.Less(layer.IndexOf(parent.Root), layer.IndexOf(child.Root), "子窓が親より前にない");
        }

        [Test]
        public void OverlayOfParentStaysAboveChildUntilClosed()
        {
            var layer = new VisualElement();
            layer.Add(parent.Root);
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var overlay = AddOverlayTo(parent);

            overlay.Open();
            parent.BringToFront();
            var other = new VisualElement();
            layer.Add(other);
            Assert.Less(layer.IndexOf(child.Root), layer.IndexOf(parent.Root), "開いた重なりが子窓に隠れる");

            overlay.Close();
            Assert.Less(layer.IndexOf(parent.Root), layer.IndexOf(child.Root), "閉じても子窓が親の下に残る");
            Assert.Less(layer.IndexOf(child.Root), layer.IndexOf(other), "閉じただけで、他の窓の前へ出た");
        }

        [Test]
        public void AddingChildToDisposedWindowThrows()
        {
            parent.Dispose();

            Assert.Throws<ObjectDisposedException>(
                () => parent.AddChildWindow("Detail", new Vector2(200f, 100f)), "破棄済みの窓に子窓を足せる");
        }

        [Test]
        public void CascadeReturnsToFirstPosition()
        {
            using var window = new UIWindow("Camera", "Focus", 10);

            Assert.AreEqual(parent.Bounds.position, window.Bounds.position, "初期位置が右下へずれ続ける");
        }

        [Test]
        public void OpeningOverlayClosesOtherOverlayInFamily()
        {
            var layer = new VisualElement();
            layer.Add(parent.Root);
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var parentOverlay = AddOverlayTo(parent);
            var childOverlay = AddOverlayTo(child);

            parentOverlay.Open();
            childOverlay.Open();

            Assert.IsFalse(parentOverlay.IsOpen, "親の重なりが開いたまま");
            Assert.AreEqual(1, layer.Query(className: AnchoredOverlay.BackdropClass).ToList().Count, "板が 1 枚ではない");
        }

        [Test]
        public void ChildAddedWhileOverlayIsOpenStaysBehindParent()
        {
            var layer = new VisualElement();
            layer.Add(parent.Root);
            AddOverlayTo(parent).Open();
            var backdrop = layer.Q(className: AnchoredOverlay.BackdropClass);
            var other = new VisualElement();
            layer.Add(other);

            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));

            Assert.Less(layer.IndexOf(child.Root), layer.IndexOf(parent.Root), "足した子窓が重なりを隠す");
            Assert.Less(layer.IndexOf(child.Root), layer.IndexOf(backdrop), "足した子窓が、重なりの板より前に出た");
            Assert.AreEqual(layer.IndexOf(parent.Root) - 1, layer.IndexOf(backdrop), "重なりの板が、窓の直下から外れた");
            Assert.Less(layer.IndexOf(parent.Root), layer.IndexOf(other), "子窓を足しただけで、グループが他の窓の前へ出た");
        }

        [Test]
        public void BringingGrandchildToFrontRaisesItsParentAboveSibling()
        {
            var layer = new VisualElement();
            layer.Add(parent.Root);
            var first = parent.AddChildWindow("First", new Vector2(200f, 100f));
            var second = parent.AddChildWindow("Second", new Vector2(200f, 100f));
            var grandchild = first.AddChildWindow("Detail", new Vector2(200f, 100f));

            grandchild.BringToFront();

            Assert.Less(layer.IndexOf(second.Root), layer.IndexOf(first.Root), "孫窓の親が兄弟の下に残る");
            Assert.Less(layer.IndexOf(first.Root), layer.IndexOf(grandchild.Root), "孫窓が親より前にない");
        }

        [Test]
        public void OpeningOverlayOfChildBringsParentWithIt()
        {
            var layer = new VisualElement();
            layer.Add(parent.Root);
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var other = new VisualElement();
            layer.Add(other);

            AddOverlayTo(child).Open();

            Assert.Less(layer.IndexOf(other), layer.IndexOf(parent.Root), "親が他の窓の下に残る");
        }

        [Test]
        public void ChildAddedWhileSiblingOverlayIsOpenDoesNotCoverIt()
        {
            var layer = new VisualElement();
            layer.Add(parent.Root);
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            AddOverlayTo(child).Open();
            var backdrop = layer.Q(className: AnchoredOverlay.BackdropClass);

            var added = parent.AddChildWindow("Added", new Vector2(200f, 100f));

            Assert.Less(layer.IndexOf(added.Root), layer.IndexOf(child.Root), "足した子窓が重なりを隠す");
            Assert.Less(layer.IndexOf(parent.Root), layer.IndexOf(added.Root), "足した子窓が親の下に隠れる");
            Assert.AreEqual(layer.IndexOf(child.Root) - 1, layer.IndexOf(backdrop), "重なりの板が、窓の直下から外れた");
        }

        [Test]
        public void PressingWhileOverlayIsOpenKeepsBackdropUnderWindow()
        {
            var layer = new VisualElement();
            layer.Add(parent.Root);
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            AddOverlayTo(child).Open();
            var backdrop = layer.Q(className: AnchoredOverlay.BackdropClass);

            child.BringToFrontOnPress();

            Assert.AreEqual(layer.IndexOf(child.Root) - 1, layer.IndexOf(backdrop), "重なりの板が、窓の直下から外れた");
        }

        [Test]
        public void EndingChildMoveNotifiesParentBoundsChange()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var isParentNotified = false;
            parent.BoundsChanged += () => isParentNotified = true;

            child.EndMove();

            Assert.IsTrue(isParentNotified, "子窓で動かした親の位置が保存されない");
        }

        [Test]
        public void HidingParentClosesOverlayOfChild()
        {
            var layer = new VisualElement();
            layer.Add(parent.Root);
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var overlay = AddOverlayTo(child);
            overlay.Open();

            parent.IsVisible.Value = false;

            Assert.IsFalse(overlay.IsOpen, "隠れた窓の重なりが開いたまま");
        }

        [Test]
        public void AddingPartToDisposedWindowThrows()
        {
            var title = new UiValue<string>("before");
            var part = new LabelPart(title);
            parent.Dispose();

            Assert.Throws<ObjectDisposedException>(() => parent.Add(part), "破棄済みの窓にパーツを足せる");
            title.Value = "after";
            Assert.AreEqual("before", part.Label.Value, "渡したパーツが破棄されず、購読が残る");
        }

        [Test]
        public void AddingPlacedPartToDisposedWindowKeepsPart()
        {
            using var owner = new UIWindow("Camera", "Focus", 1);
            var title = new UiValue<string>("before");
            var part = owner.Add(new LabelPart(title));
            parent.Dispose();

            Assert.Throws<ObjectDisposedException>(() => parent.Add(part), "破棄済みの窓にパーツを足せる");
            title.Value = "after";
            Assert.AreEqual("after", part.Label.Value, "ほかの窓のパーツが破棄された");
        }

        [Test]
        public void AddChildWindowWhileSameChildIsDisposingCreatesNewChild()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            UIWindow recreated = null;
            var awaiter = child.AddButton("Run").OnClickAsync().GetAwaiter();
            awaiter.OnCompleted(() => recreated = parent.AddChildWindow("Detail", new Vector2(200f, 100f)));

            child.Dispose();

            Assert.AreNotSame(child, recreated, "破棄中の子窓が返った");
            Assert.AreSame(recreated, parent.AddChildWindow("Detail", new Vector2(200f, 100f)), "作り直した子窓が、一覧から外れた");
        }

        [Test]
        public void AddingPartPlacedInOtherWindowThrows()
        {
            using var owner = new UIWindow("Camera", "Focus", 1);
            var part = owner.AddLabel("text");
            var placement = part.Root.parent;

            Assert.Throws<InvalidOperationException>(() => parent.Add(part), "ほかの窓のパーツを足せる");
            Assert.AreSame(placement, part.Root.parent, "ほかの窓のパーツが移された");
        }

        [Test]
        public void AddingDisposedPartThrows()
        {
            var part = parent.AddLabel("text");
            part.Dispose();

            Assert.Throws<ObjectDisposedException>(() => parent.Add(part), "破棄したパーツを足せる");
        }

        [Test]
        public void AddingSamePartTwiceThrows()
        {
            var part = parent.AddLabel("text");

            Assert.Throws<InvalidOperationException>(() => parent.Add(part), "同じパーツを 2 回足せる");
        }

        [Test]
        public void DisposingChildDoesNotDisposeParent()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var isParentDisposed = false;
            parent.Disposed += _ => isParentDisposed = true;

            child.Dispose();

            Assert.IsFalse(isParentDisposed, "子窓の破棄で親まで破棄された");
        }

        [Test]
        public void ResizeIsIgnoredWhenNotResizable()
        {
            parent.SetBounds(new Rect(0f, 0f, 300f, 200f));
            parent.IsResizable.Value = false;

            parent.Resize(new Vector2(50f, 50f));

            Assert.AreEqual(new Vector2(300f, 200f), parent.Bounds.size, "固定の窓の大きさが変わった");
            Assert.AreEqual(DisplayStyle.None, parent.Root.Q("resize-handle").style.display.value, "つまみが隠れていない");
        }

        [Test]
        public void ResizeWorksByDefault()
        {
            parent.SetBounds(new Rect(0f, 0f, 300f, 200f));

            parent.Resize(new Vector2(50f, 50f));

            Assert.AreEqual(new Vector2(350f, 250f), parent.Bounds.size, "既定の窓の大きさが変わらない");
        }

        [Test]
        public void DisposingParentDisposesChildren()
        {
            var child = parent.AddChildWindow("Detail", new Vector2(200f, 100f));
            var isChildDisposed = false;
            child.Disposed += _ => isChildDisposed = true;

            parent.Dispose();

            Assert.IsTrue(isChildDisposed, "親を破棄しても子窓が残る");
        }

        [Test]
        public void DisposeRaisesDisposedOnce()
        {
            var count = 0;
            parent.Disposed += _ => count++;

            parent.Dispose();
            parent.Dispose();

            Assert.AreEqual(1, count, "Disposed が 1 回ではない");
        }

        [Test]
        public void SetDefaultsAppliesSizeAndVisibility()
        {
            parent.SetDefaults(new Vector2(300f, 150f), false);

            Assert.AreEqual(new Vector2(300f, 150f), parent.Bounds.size, "既定の大きさが効かない");
            Assert.IsFalse(parent.IsVisible.Value, "既定の表示状態が効かない");
        }

        [Test]
        public void SetDefaultsClampsSizeBelowMinimum()
        {
            parent.SetDefaults(new Vector2(1f, 1f), true);

            Assert.AreEqual(new Vector2(120f, 60f), parent.Bounds.size, "最小の大きさに切り上がらない");
        }
    }
}
