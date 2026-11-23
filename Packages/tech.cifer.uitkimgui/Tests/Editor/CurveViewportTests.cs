using NUnit.Framework;
using UnityEngine;

namespace UitkImgui.Tests
{
    public sealed class CurveViewportTests
    {
        private static readonly Rect Area = new(10f, 20f, 200f, 100f);
        private const float Padding = 4f;

        [Test]
        public void ToPosition_はカーブの左下と右上を_余白を除いた領域の隅へ置く()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, Padding);

            Assert.AreEqual(new Vector2(14f, 116f), viewport.ToPosition(0f, 0f), "左下");
            Assert.AreEqual(new Vector2(206f, 24f), viewport.ToPosition(1f, 1f), "右上");
        }

        [Test]
        public void ToTimeValue_は_ToPosition_の逆になる()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 2f, 5f), Area, Padding);

            var timeValue = viewport.ToTimeValue(viewport.ToPosition(1.25f, 3f));

            Assert.AreEqual(1.25f, timeValue.x, 1e-4f, "time");
            Assert.AreEqual(3f, timeValue.y, 1e-4f, "value");
        }

        [Test]
        public void ToTimeValue_は範囲の外を指しても_範囲の端に収める()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, Padding);

            var timeValue = viewport.ToTimeValue(new Vector2(-100f, 1000f));

            Assert.AreEqual(0f, timeValue.x, 1e-4f, "time");
            Assert.AreEqual(0f, timeValue.y, 1e-4f, "value");
        }

        [Test]
        public void Fit_は_0_から離れたカーブでも_value_0_を範囲に入れる()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 2f, 1f, 4f), Area, Padding);

            Assert.AreEqual(116f, viewport.ToPosition(0f, 0f).y, 1e-3f, "value = 0 は、領域の下端");
            Assert.AreEqual(24f, viewport.ToPosition(1f, 4f).y, 1e-3f, "最大の value は、領域の上端");
        }

        [Test]
        public void Fit_は値が一定で_0_のカーブを_領域の中央に置く()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Constant(0f, 1f, 0f), Area, Padding);

            Assert.AreEqual(70f, viewport.ToPosition(0.5f, 0f).y, 1e-3f);
        }

        [Test]
        public void ToPosition_は範囲の外の_value_を端に張り付けない()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 1f, 1f, 2f), Area, Padding);

            Assert.AreEqual(116f, viewport.ToPosition(0f, 0f).y, 1e-3f, "範囲の下端");
            Assert.Greater(viewport.ToPosition(0f, -1f).y, 116f, "範囲の下端より下");
        }

        [Test]
        public void Fit_はキーの間でふくらむ値も範囲に入れる()
        {
            var curve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 10f), new Keyframe(1f, 0f, -10f, 0f));

            var viewport = CurveViewport.Fit(curve, Area, Padding);

            Assert.Less(viewport.ToPosition(0.5f, curve.Evaluate(0.5f)).y, Area.y + Padding + 1e-3f, "山の頂上が領域の上に収まる");
        }

        [Test]
        public void ToSlope_は_ToHandleOffset_の逆になる()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 2f, 5f), Area, Padding);

            var slope = viewport.ToSlope(viewport.ToHandleOffset(1.5f, 30f));

            Assert.AreEqual(1.5f, slope, 1e-4f);
        }

        [Test]
        public void ToHandleOffset_は傾きによらず_画面上で同じ長さになる()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, Padding);

            Assert.AreEqual(30f, viewport.ToHandleOffset(0.2f, 30f).magnitude, 1e-3f, "ゆるい傾き");
            Assert.AreEqual(30f, viewport.ToHandleOffset(50f, 30f).magnitude, 1e-3f, "急な傾き");
        }
    }
}
