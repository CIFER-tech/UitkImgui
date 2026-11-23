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
    }
}
