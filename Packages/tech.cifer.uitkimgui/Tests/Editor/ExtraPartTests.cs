using NUnit.Framework;
using R3;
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
        public void Space_の高さを後から変えられる()
        {
            var height = new ReactiveProperty<float>(8f);
            var space = window.AddSpace(height);

            height.Value = 20f;

            Assert.AreEqual(20f, space.Root.style.height.value.value);
        }

        [Test]
        public void Foldout_を折りたたむと中身が非表示になる()
        {
            var foldout = window.AddFoldout("Group");
            var label = foldout.AddLabel("inner");

            foldout.Expanded.Value = false;

            Assert.AreEqual(DisplayStyle.None, label.Root.parent.style.display.value);
        }

        [Test]
        public void Foldout_の中のパーツは_Foldout_と一緒に破棄される()
        {
            var foldout = window.AddFoldout("Group");
            var label = foldout.AddLabel("inner");

            foldout.Dispose();

            Assert.IsNull(label.Root.parent, "Foldout の破棄で中のパーツが残っている");
        }

        [Test]
        public void IntField_の_Current_は数値の文字列()
        {
            var field = window.AddIntField("Count", 3);

            field.Value.Value = 42;

            Assert.AreEqual("42", field.Current.CurrentValue);
        }

        [Test]
        public void Vector3_の_Current_は成分を並べた文字列()
        {
            var field = window.AddVector3("Pos", new Vector3(1f, 2f, 3f));

            Assert.AreEqual("(1, 2, 3)", field.Current.CurrentValue);
        }

        [Test]
        public void Color_の_Current_は_16進数の文字列()
        {
            var color = window.AddColor("Tint", Color.red);

            Assert.AreEqual("#FF0000FF", color.Current.CurrentValue);
        }

        [Test]
        public void Color_の値を書くと見本の色が変わる()
        {
            var color = window.AddColor("Tint");

            color.Value.Value = Color.blue;

            Assert.AreEqual(Color.blue, color.Root.Q("swatch").style.backgroundColor.value);
        }

        [Test]
        public void RangeSlider_の_Current_は下限と上限()
        {
            var range = window.AddRangeSlider("Range", 0f, 10f, new Vector2(2f, 8f));

            Assert.AreEqual("2 - 8", range.Current.CurrentValue);
        }

        [Test]
        public void IntRangeSlider_の_Current_は下限と上限()
        {
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));

            Assert.AreEqual("2 - 8", range.Current.CurrentValue);
        }

        [Test]
        public void IntRangeSlider_は範囲の外の値を範囲に収める()
        {
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));

            range.Value.Value = new Vector2Int(-5, 20);

            Assert.AreEqual(new Vector2Int(0, 10), range.Value.Value);
        }

        [Test]
        public void IntRangeSlider_は_Min_と_Max_を変えると_Value_を範囲に収め直す()
        {
            var min = new ReactiveProperty<int>(0);
            var max = new ReactiveProperty<int>(10);
            var range = window.AddIntRangeSlider("Range", min, max, new Vector2Int(2, 8));

            max.Value = 5;

            Assert.AreEqual(new Vector2Int(2, 5), range.Value.Value);
        }

        [Test]
        public void IntRangeSlider_は_Min_が_Max_より大きくても範囲の端が入れ替わるだけ()
        {
            var range = window.AddIntRangeSlider("Range", 10, 0, new Vector2Int(2, 8));

            Assert.AreEqual(new Vector2Int(2, 8), range.Value.Value);
        }

        [Test]
        public void IntRangeSlider_は範囲の外の整数欄の入力を範囲に収める()
        {
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));

            range.Root.Q<IntegerField>("upper").value = 99;

            Assert.AreEqual(new Vector2Int(2, 10), range.Value.Value);
        }

        [Test]
        public void IntRangeSlider_はバーを丸ごと動かしても幅を保つ()
        {
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));

            range.Root.Q<MinMaxSlider>("input").value = new Vector2(2.5f, 8.5f);

            Assert.AreEqual(new Vector2Int(2, 8), range.Value.Value);
        }

        [Test]
        public void IntRangeSlider_は片端だけ動かすと_その端だけ丸める()
        {
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));

            range.Root.Q<MinMaxSlider>("input").value = new Vector2(3.4f, 8f);

            Assert.AreEqual(new Vector2Int(3, 8), range.Value.Value);
        }

        [Test]
        public void ProgressBar_の_Current_は割合()
        {
            var bar = window.AddProgressBar("Load", 0f, 200f, 50f);

            Assert.AreEqual("25%", bar.Current.CurrentValue);
        }

        [Test]
        public void Log_は最大行数を超えると古い行を捨てる()
        {
            var log = window.AddLog(2);

            log.Add("a");
            log.Add("b");
            log.Add("c");

            var scroll = log.Root.Q<ScrollView>("scroll");
            Assert.AreEqual(2, scroll.contentContainer.childCount, "行数が最大行数を超えた");
            Assert.AreEqual("c", log.Current.CurrentValue);
            Assert.AreEqual("c", ((Label)scroll.contentContainer[1]).text, "最新の行が末尾にない");
        }

        [Test]
        public void Image_の_Current_はテクスチャ名()
        {
            var texture = new Texture2D(1, 1) { name = "Sample" };
            var image = window.AddImage("Preview", texture);

            Assert.AreEqual("Sample", image.Current.CurrentValue);
            Object.DestroyImmediate(texture);
        }
    }
}
