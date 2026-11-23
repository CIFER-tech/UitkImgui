using NUnit.Framework;
using UnityEngine;

namespace UitkImgui.Tests
{
    public sealed class CurveViewportTests
    {
        private static readonly Rect Area = new(10f, 20f, 200f, 100f);
        private const float Padding = 4f;
        private static readonly Vector2 PaddingVector = new(Padding, Padding);

        [Test]
        public void Zoomed_はアンカの下の点を動かさずに拡大する()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, PaddingVector);
            var anchor = viewport.ToPosition(0.25f, 0.75f);

            var zoomed = viewport.Zoomed(anchor, 2f);

            var after = zoomed.ToPosition(0.25f, 0.75f);
            Assert.AreEqual(anchor.x, after.x, 1e-3f, "アンカの x");
            Assert.AreEqual(anchor.y, after.y, 1e-3f, "アンカの y");
            Assert.AreEqual(viewport.PixelsPerTime * 2f, zoomed.PixelsPerTime, 1e-3f, "1 time あたりの画素数");
        }

        [Test]
        public void Zoomed_は縮小するほど表示範囲が広がる()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, PaddingVector);

            var zoomed = viewport.Zoomed(viewport.ToPosition(0.5f, 0.5f), 0.5f);

            Assert.AreEqual(2f, zoomed.EndTime - zoomed.BeginTime, 1e-4f);
        }

        [Test]
        public void Zoomed_は下限より狭い範囲を拡大しても_範囲が広がらない()
        {
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.0005f, 1f));
            var viewport = CurveViewport.Fit(curve, Area, PaddingVector);
            var spanBefore = viewport.EndTime - viewport.BeginTime;

            var zoomed = viewport.Zoomed(viewport.ToPosition(0.00025f, 0.5f), 1.15f);

            Assert.LessOrEqual(zoomed.EndTime - zoomed.BeginTime, spanBefore + 1e-7f);
        }

        [Test]
        public void Zoomed_は拡大しすぎても範囲が下限より小さくならない()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, PaddingVector);

            var zoomed = viewport.Zoomed(viewport.ToPosition(0.5f, 0.5f), 1e9f);

            Assert.GreaterOrEqual(zoomed.EndTime - zoomed.BeginTime, 1e-3f - 1e-6f);
        }

        [Test]
        public void Panned_は中身をポインタの動きと同じ向きへ動かす()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, PaddingVector);
            var before = viewport.ToPosition(0.5f, 0.5f);

            var after = viewport.Panned(new Vector2(10f, -6f)).ToPosition(0.5f, 0.5f);

            Assert.AreEqual(before.x + 10f, after.x, 1e-3f, "x");
            Assert.AreEqual(before.y - 6f, after.y, 1e-3f, "y");
        }

        [Test]
        public void Zoomed_と_Panned_は領域が余白より小さいとき何もしない()
        {
            var tinyArea = new Rect(0f, 0f, 10f, 10f);
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), tinyArea, new Vector2(8f, 8f));

            var zoomed = viewport.Zoomed(new Vector2(5f, 5f), 2f);
            var panned = viewport.Panned(new Vector2(3f, 3f));

            Assert.AreEqual(viewport.BeginTime, zoomed.BeginTime, "Zoomed の BeginTime");
            Assert.AreEqual(viewport.EndTime, zoomed.EndTime, "Zoomed の EndTime");
            Assert.AreEqual(viewport.BeginTime, panned.BeginTime, "Panned の BeginTime");
            Assert.AreEqual(viewport.MaxValue, panned.MaxValue, "Panned の MaxValue");
        }

        [Test]
        public void WithArea_は開始が大きく幅が小さくても_何度呼んでも幅が変わらない()
        {
            var curve = new AnimationCurve(new Keyframe(1000f, 0f), new Keyframe(1000.001f, 1f));
            var viewport = CurveViewport.Fit(curve, Area, PaddingVector);
            var expectedPixelsPerTime = viewport.PixelsPerTime;

            for (var i = 0; i < 100; i++)
            {
                viewport = viewport.WithArea(Area);
            }

            Assert.AreEqual(expectedPixelsPerTime, viewport.PixelsPerTime, "1 time あたりの画素数");
        }

        [Test]
        public void Panned_は開始が大きく幅が小さくても_何度動かしても幅が変わらない()
        {
            var curve = new AnimationCurve(new Keyframe(1000f, 0f), new Keyframe(1000.001f, 1f));
            var viewport = CurveViewport.Fit(curve, Area, PaddingVector);
            var expectedPixelsPerTime = viewport.PixelsPerTime;

            for (var i = 0; i < 100; i++)
            {
                viewport = viewport.Panned(new Vector2(1f, 0f)).Panned(new Vector2(-1f, 0f));
            }

            Assert.AreEqual(expectedPixelsPerTime, viewport.PixelsPerTime, "1 time あたりの画素数");
        }

        [Test]
        public void WithArea_は範囲を変えずに領域だけ差し替える()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, PaddingVector);

            var resized = viewport.WithArea(new Rect(0f, 0f, 400f, 200f));

            Assert.AreEqual(0f, resized.BeginTime, 1e-4f, "BeginTime");
            Assert.AreEqual(1f, resized.EndTime, 1e-4f, "EndTime");
            Assert.AreEqual(new Rect(0f, 0f, 400f, 200f), resized.Area, "Area");
        }

        [Test]
        public void ToPosition_はカーブの左下と右上を_余白を除いた領域の隅へ置く()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, PaddingVector);

            Assert.AreEqual(new Vector2(14f, 116f), viewport.ToPosition(0f, 0f), "左下");
            Assert.AreEqual(new Vector2(206f, 24f), viewport.ToPosition(1f, 1f), "右上");
        }

        [Test]
        public void ToTimeValue_は_ToPosition_の逆になる()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 2f, 5f), Area, PaddingVector);

            var timeValue = viewport.ToTimeValue(viewport.ToPosition(1.25f, 3f));

            Assert.AreEqual(1.25f, timeValue.x, 1e-4f, "time");
            Assert.AreEqual(3f, timeValue.y, 1e-4f, "value");
        }

        [Test]
        public void ToTimeValue_は範囲の外を指しても_範囲の端に収める()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, PaddingVector);

            var timeValue = viewport.ToTimeValue(new Vector2(-100f, 1000f));

            Assert.AreEqual(0f, timeValue.x, 1e-4f, "time");
            Assert.AreEqual(0f, timeValue.y, 1e-4f, "value");
        }

        [Test]
        public void Fit_は値が一定のカーブを_領域の中央に置く()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Constant(0f, 1f, 3f), Area, PaddingVector);

            Assert.AreEqual(70f, viewport.ToPosition(0.5f, 3f).y, 1e-3f);
        }

        [Test]
        public void ToPosition_は範囲の外の_value_を端に張り付けない()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 1f, 1f, 2f), Area, PaddingVector);

            Assert.AreEqual(116f, viewport.ToPosition(0f, 1f).y, 1e-3f, "範囲の下端");
            Assert.Greater(viewport.ToPosition(0f, 0f).y, 116f, "範囲の下端より下");
        }

        [Test]
        public void Fit_はキーの間でふくらむ値も範囲に入れる()
        {
            var curve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 10f), new Keyframe(1f, 0f, -10f, 0f));

            var viewport = CurveViewport.Fit(curve, Area, PaddingVector);

            Assert.Less(viewport.ToPosition(0.5f, curve.Evaluate(0.5f)).y, Area.y + Padding + 1e-3f, "山の頂上が領域の上に収まる");
        }

        [Test]
        public void ToSlope_は_ToHandleOffset_の逆になる()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 2f, 5f), Area, PaddingVector);

            var slope = viewport.ToSlope(viewport.ToHandleOffset(1.5f, 30f));

            Assert.AreEqual(1.5f, slope, 1e-4f);
        }

        [Test]
        public void ToHandleOffset_は傾きによらず_画面上で同じ長さになる()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, PaddingVector);

            Assert.AreEqual(30f, viewport.ToHandleOffset(0.2f, 30f).magnitude, 1e-3f, "ゆるい傾き");
            Assert.AreEqual(30f, viewport.ToHandleOffset(50f, 30f).magnitude, 1e-3f, "急な傾き");
        }

        [Test]
        public void ToHandleOffsetStaysFiniteForHugeSlope()
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, PaddingVector);

            var offset = viewport.ToHandleOffset(1e30f, 30f);

            Assert.AreEqual(30f, offset.magnitude, 1e-3f);
        }

        [TestCase(float.PositiveInfinity, -30f)]
        [TestCase(float.NegativeInfinity, 30f)]
        public void ToHandleOffsetPointsStraightVerticallyForInfiniteSlope(float slope, float expectedY)
        {
            var viewport = CurveViewport.Fit(AnimationCurve.Linear(0f, 0f, 1f, 1f), Area, PaddingVector);

            var offset = viewport.ToHandleOffset(slope, 30f);

            Assert.AreEqual(0f, offset.x, 1e-3f, "x");
            Assert.AreEqual(expectedY, offset.y, 1e-3f, "y");
        }
    }
}
