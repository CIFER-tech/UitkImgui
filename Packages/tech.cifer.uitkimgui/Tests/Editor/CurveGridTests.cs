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
        public void NiceStepReturnsOneTwoOrFiveTimesPowerOfTenForAboutFourLines(float span, float expected)
        {
            Assert.AreEqual(expected, CurveGrid.NiceStep(span, 4), expected * 1e-3f);
        }

        [Test]
        public void TryGetLineIndexRangeReturnsIndicesInsideRange()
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
        public void TryGetLineIndexRangeRejectsBrokenRangeOrStep(float end, float step)
        {
            var isUsable = CurveGrid.TryGetLineIndexRange(0f, end, step, out _, out _);

            Assert.IsFalse(isUsable);
        }

        [Test]
        public void TryGetLineIndexRangeRejectsStepFromInfiniteSpan()
        {
            var step = CurveGrid.NiceStep(float.PositiveInfinity, 4);

            var isUsable = CurveGrid.TryGetLineIndexRange(0f, float.PositiveInfinity, step, out _, out _);

            Assert.IsFalse(isUsable);
        }
    }
}
