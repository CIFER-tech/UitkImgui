using NUnit.Framework;

namespace UitkImgui.Tests
{
    public sealed class CurveGridTests
    {
        [TestCase(1f, 0.2f)]
        [TestCase(0.7f, 0.2f)]
        [TestCase(10f, 2f)]
        [TestCase(8f, 2f)]
        [TestCase(100f, 20f)]
        [TestCase(20f, 5f)]
        [TestCase(0.001f, 0.0002f)]
        public void NiceStep_は_span_を_4_本ほどに区切る_1_2_5_の冪倍を返す(float span, float expected)
        {
            Assert.AreEqual(expected, CurveGrid.NiceStep(span, 4), expected * 1e-3f);
        }

        [Test]
        public void TryGetLineIndexRange_は範囲の中の線の番号を返す()
        {
            var isUsable = CurveGrid.TryGetLineIndexRange(0f, 1f, 0.2f, out var firstIndex, out var lastIndex);

            Assert.IsTrue(isUsable, "使えるか");
            Assert.AreEqual(0, firstIndex, "最初の番号");
            Assert.AreEqual(5, lastIndex, "最後の番号");
        }

        [TestCase(float.PositiveInfinity, 1f)]
        [TestCase(float.NaN, 1f)]
        [TestCase(1f, 0f)]
        [TestCase(1e12f, 1f)]
        public void TryGetLineIndexRange_は壊れた範囲や刻みでは引かない(float end, float step)
        {
            var isUsable = CurveGrid.TryGetLineIndexRange(0f, end, step, out _, out _);

            Assert.IsFalse(isUsable);
        }

        [Test]
        public void TryGetLineIndexRange_は_Infinity_の幅から作った刻みでは引かない()
        {
            var step = CurveGrid.NiceStep(float.PositiveInfinity, 4);

            var isUsable = CurveGrid.TryGetLineIndexRange(0f, float.PositiveInfinity, step, out _, out _);

            Assert.IsFalse(isUsable);
        }
    }
}
