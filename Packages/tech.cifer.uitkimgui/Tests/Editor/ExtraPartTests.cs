using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class ExtraPartTests
    {
        private UIWindow window;

        [SetUp]
        public void SetUp()
        {
            window = new UIWindow("Test", "Extra", 0);
        }

        [TearDown]
        public void TearDown()
        {
            window.Dispose();
        }

        [Test]
        public void SpaceHeightCanChangeLater()
        {
            var height = new UiValue<float>(8f);
            var space = window.AddSpace(height);

            height.Value = 20f;

            Assert.AreEqual(20f, space.Root.style.height.value.value);
        }

        [Test]
        public void FoldoutCollapseHidesContent()
        {
            var foldout = window.AddFoldout("Group");
            var label = foldout.AddLabel("inner");

            foldout.IsExpanded.Value = false;

            Assert.AreEqual(DisplayStyle.None, label.Root.parent.style.display.value);
        }

        [Test]
        public void AddingPartToDisposedFoldoutThrowsAndDisposesPart()
        {
            var foldout = window.AddFoldout("Group");
            var title = new UiValue<string>("before");
            var part = new LabelPart(title);
            foldout.Dispose();

            Assert.Throws<System.ObjectDisposedException>(() => foldout.Add(part), "破棄済みの Foldout にパーツを足せる");
            title.Value = "after";
            Assert.AreEqual("before", part.Label.Value, "渡したパーツが破棄されず、購読が残る");
        }

        [Test]
        public void AddingPlacedPartToDisposedFoldoutKeepsPart()
        {
            var foldout = window.AddFoldout("Group");
            var title = new UiValue<string>("before");
            var part = window.Add(new LabelPart(title));
            var parent = part.Root.parent;
            foldout.Dispose();

            Assert.Throws<System.ObjectDisposedException>(() => foldout.Add(part), "破棄済みの Foldout にパーツを足せる");
            title.Value = "after";
            Assert.AreEqual("after", part.Label.Value, "ほかの窓のパーツが破棄された");
            Assert.AreSame(parent, part.Root.parent, "ほかの窓のパーツが移された");
        }

        [Test]
        public void AddingPartPlacedInWindowToFoldoutThrows()
        {
            var foldout = window.AddFoldout("Group");
            var part = window.AddLabel("text");
            var placement = part.Root.parent;

            Assert.Throws<System.InvalidOperationException>(() => foldout.Add(part), "窓のパーツを Foldout に足せる");
            Assert.AreSame(placement, part.Root.parent, "窓のパーツが移された");
        }

        [Test]
        public void FoldoutChildPartsDisposeWithFoldout()
        {
            var foldout = window.AddFoldout("Group");
            var label = foldout.AddLabel("inner");

            foldout.Dispose();

            Assert.IsNull(label.Root.parent, "Foldout の破棄で中のパーツが残っている");
        }

        [Test]
        public void IntFieldCurrentIsNumberString()
        {
            var field = window.AddIntField("Count", 3);

            field.Value.Value = 42;

            Assert.AreEqual("42", field.Current.Value);
        }

        [Test]
        public void Vector3CurrentListsComponents()
        {
            var field = window.AddVector3("Pos", new Vector3(1f, 2f, 3f));

            Assert.AreEqual("(1, 2, 3)", field.Current.Value);
        }

        [Test]
        public void ColorCurrentIsHexString()
        {
            var color = window.AddColor("Tint", Color.red);

            Assert.AreEqual("#FF0000FF", color.Current.Value);
        }

        [Test]
        public void ColorValueChangesSwatchColor()
        {
            var color = window.AddColor("Tint");

            color.Value.Value = Color.blue;

            Assert.AreEqual(Color.blue, color.Root.Q("swatch").style.backgroundColor.value);
        }

        [Test]
        public void RangeSliderCurrentIsLowerAndUpper()
        {
            var range = window.AddRangeSlider("Range", 0f, 10f, new Vector2(2f, 8f));

            Assert.AreEqual("2 - 8", range.Current.Value);
        }

        [Test]
        public void IntRangeSliderCurrentIsLowerAndUpper()
        {
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));

            Assert.AreEqual("2 - 8", range.Current.Value);
        }

        [Test]
        public void IntRangeSliderClampsValueOutsideRange()
        {
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));

            range.Value.Value = new Vector2Int(-5, 20);

            Assert.AreEqual(new Vector2Int(0, 10), range.Value.Value);
        }

        [Test]
        public void IntRangeSliderReclampsValueWhenMinOrMaxChanges()
        {
            var min = new UiValue<int>(0);
            var max = new UiValue<int>(10);
            var range = window.AddIntRangeSlider("Range", min, max, new Vector2Int(2, 8));

            max.Value = 5;

            Assert.AreEqual(new Vector2Int(2, 5), range.Value.Value);
        }

        [Test]
        public void IntRangeSliderSwapsEndsWhenMinExceedsMax()
        {
            var range = window.AddIntRangeSlider("Range", 10, 0, new Vector2Int(2, 8));

            Assert.AreEqual(new Vector2Int(2, 8), range.Value.Value);
        }

        [Test]
        public void IntRangeSliderClampsFieldInputOutsideRange()
        {
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));

            range.SetValueFromUi(2, 99);

            Assert.AreEqual(new Vector2Int(2, 10), range.Value.Value);
        }

        [Test]
        public void IntRangeSliderKeepsWidthWhenBarMoves()
        {
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));

            range.SetValueFromSlider(new Vector2(2.5f, 8.5f));

            Assert.AreEqual(new Vector2Int(2, 8), range.Value.Value);
        }

        [Test]
        public void IntRangeSliderClampsOnlyMovedEnd()
        {
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));

            range.SetValueFromSlider(new Vector2(3.4f, 8f));

            Assert.AreEqual(new Vector2Int(3, 8), range.Value.Value);
        }

        [Test]
        public void ProgressBarCurrentIsRatio()
        {
            var bar = window.AddProgressBar("Load", 0f, 200f, 50f);

            Assert.AreEqual("25%", bar.Current.Value);
        }

        [Test]
        public void LogDropsOldLinesBeyondMaxLines()
        {
            var log = window.AddLog(2);

            log.Add("a");
            log.Add("b");
            log.Add("c");

            var scroll = log.Root.Q<ScrollView>("scroll");
            Assert.AreEqual(2, scroll.contentContainer.childCount, "行数が最大行数を超えた");
            Assert.AreEqual("c", log.Current.Value);
            Assert.AreEqual("c", ((Label)scroll.contentContainer[1]).text, "最新の行が末尾にない");
        }

        [Test]
        public void ImageCurrentIsTextureName()
        {
            var texture = new Texture2D(1, 1) { name = "Sample" };
            var image = window.AddImage("Preview", texture);

            Assert.AreEqual("Sample", image.Current.Value);
            Object.DestroyImmediate(texture);
        }
    }
}
