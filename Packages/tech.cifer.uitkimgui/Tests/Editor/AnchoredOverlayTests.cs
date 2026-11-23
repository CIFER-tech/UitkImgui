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
        public void Close_は開いていたときだけ_Closed_を通知する()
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
        public void 開いていない重なりを_Close_しても_Closed_は通知しない()
        {
            var overlay = CreateOverlay();
            var closedCount = 0;
            overlay.Closed += () => closedCount++;

            overlay.Close();

            Assert.AreEqual(0, closedCount);
        }

        [TestCase(100f, 0f, 400f, 150f, 100f)]
        [TestCase(300f, 0f, 400f, 150f, 250f)]
        [TestCase(-20f, 0f, 400f, 150f, 0f)]
        [TestCase(100f, 0f, 100f, 150f, 0f)]
        public void ClampTopKeepsOverlayInsidePanel(float desiredTop, float minTop, float maxBottom, float height, float expectedTop)
        {
            Assert.AreEqual(expectedTop, AnchoredOverlay.ClampTop(desiredTop, minTop, maxBottom, height), 1e-3f);
        }
    }
}
