using NUnit.Framework;

namespace UitkImgui.Tests
{
    public sealed class CurveInputActionTests
    {
        [Test]
        public void CurveZoomAction_はマウスのスクロールに割り当てられている()
        {
            Assert.AreEqual("<Mouse>/scroll", UI.CurveZoomAction.bindings[0].path);
        }

        [Test]
        public void CurvePanAction_はマウスの中ボタンに割り当てられている()
        {
            Assert.AreEqual("<Mouse>/middleButton", UI.CurvePanAction.bindings[0].path);
        }
    }
}
