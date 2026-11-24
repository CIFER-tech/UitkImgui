using NUnit.Framework;

namespace UitkImgui.Tests
{
    public sealed class CurveInputActionTests
    {
        [Test]
        public void CurveZoomActionIsBoundToMouseScroll()
        {
            Assert.AreEqual("<Mouse>/scroll", UI.CurveZoomAction.bindings[0].path);
        }

        [Test]
        public void CurvePanActionIsBoundToMouseMiddleButton()
        {
            Assert.AreEqual("<Mouse>/middleButton", UI.CurvePanAction.bindings[0].path);
        }
    }
}
