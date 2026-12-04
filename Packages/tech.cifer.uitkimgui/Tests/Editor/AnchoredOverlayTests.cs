using NUnit.Framework;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class AnchoredOverlayTests
    {
        private AnchoredOverlay CreateOverlay()
        {
            var host = new VisualElement();
            host.AddToClassList("uitkimgui-window");
            var home = new VisualElement();
            host.Add(home);
            var anchor = new VisualElement();
            home.Add(anchor);
            var overlay = new VisualElement();
            home.Add(overlay);
            return new AnchoredOverlay(overlay, anchor, home);
        }

        [Test]
        public void CloseRaisesClosedOnlyWhenWasOpen()
        {
            var overlay = CreateOverlay();
            var closedCount = 0;
            overlay.Closed += () => closedCount++;
            overlay.Open();

            overlay.Close();
            overlay.Close();

            Assert.AreEqual(1, closedCount);
        }

        [Test]
        public void CloseOnClosedOverlayDoesNotRaiseClosed()
        {
            var overlay = CreateOverlay();
            var closedCount = 0;
            overlay.Closed += () => closedCount++;

            overlay.Close();

            Assert.AreEqual(0, closedCount);
        }

        [TestCase(100f, 240f, 0f, 400f, 100f)]
        [TestCase(300f, 240f, 0f, 400f, 160f)]
        [TestCase(100f, 500f, 0f, 400f, 0f)]
        public void PlaceLeftKeepsOverlayInsidePanel(float anchorLeft, float width, float minLeft, float maxRight, float expectedLeft)
        {
            Assert.AreEqual(expectedLeft, AnchoredOverlay.PlaceLeft(anchorLeft, width, minLeft, maxRight), 1e-3f, "重なりの左端の位置");
        }

        [TestCase(100f, 80f, 150f, 0f, 400f, 100f)]
        [TestCase(300f, 280f, 150f, 0f, 400f, 130f)]
        [TestCase(300f, 280f, 350f, 0f, 400f, 50f)]
        [TestCase(100f, 80f, 500f, 0f, 400f, 0f)]
        public void PlaceTopKeepsOverlayInsidePanelAndOffTheAnchor(
            float belowAnchorTop, float anchorTop, float height, float minTop, float maxBottom, float expectedTop)
        {
            Assert.AreEqual(expectedTop, AnchoredOverlay.PlaceTop(belowAnchorTop, anchorTop, height, minTop, maxBottom), 1e-3f);
        }
    }
}
