using NUnit.Framework;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class TransportPartTests
    {
        private UIWindow window;

        [SetUp]
        public void SetUp()
        {
            window = new UIWindow("Test", "Transport", 0);
        }

        [TearDown]
        public void TearDown()
        {
            window.Dispose();
        }

        [TestCase(0f, 30f, "00:00:00:00")]
        [TestCase(1.5f, 30f, "00:00:01:15")]
        [TestCase(3661.5f, 30f, "01:01:01:15")]
        [TestCase(2f, 24f, "00:00:02:00")]
        [TestCase(-1f, 30f, "00:00:00:00")]
        [TestCase(1.5f, 29.97f, "00:00:01:15")]
        [TestCase(5f, 0f, "00:00:05:00")]
        [TestCase(400000f, 30f, "111:06:40:00")]
        public void TimecodeSplitsSecondsAndFrames(float seconds, float frameRate, string expected)
        {
            Assert.AreEqual(expected, TimecodeView.Format(seconds, frameRate));
        }

        [Test]
        public void ValueIsClampedToDuration()
        {
            var transport = window.AddTransport(10f, 30f);

            transport.Value.Value = 99f;
            Assert.AreEqual(10f, transport.Value.Value, "長さを超えた");

            transport.Value.Value = -5f;
            Assert.AreEqual(0f, transport.Value.Value, "0 を下回った");
        }

        [Test]
        public void ShrinkingDurationPullsValueBack()
        {
            var duration = new ReactiveProperty<float>(10f);
            var transport = window.AddTransport(duration, 30f, 8f);

            duration.Value = 5f;

            Assert.AreEqual(5f, transport.Value.Value);
        }

        [Test]
        public void ValueWriteUpdatesUiAndDoesNotRaiseOnSeek()
        {
            var transport = window.AddTransport(10f, 30f);
            var seekCount = 0;
            transport.OnSeek.Subscribe(_ => seekCount++);

            transport.Value.Value = 2.5f;

            Assert.AreEqual(2.5f, transport.Root.Q<Slider>("seek").value, "シークバに反映されない");
            Assert.AreEqual(0, seekCount, "利用側の書き込みで OnSeek が出た");
        }

        [Test]
        public void InitialTimeAboveSliderDefaultRangeIsShownOnSeekBar()
        {
            var transport = window.AddTransport(60f, 30f, 20f);

            Assert.AreEqual(20f, transport.Root.Q<Slider>("seek").value, "つまみの既定の範囲に丸められた");
        }

        [Test]
        public void CurrentShowsCurrentAndDurationTimecodes()
        {
            var transport = window.AddTransport(10f, 30f, 1.5f);

            Assert.AreEqual("00:00:01:15 / 00:00:10:00", transport.Current.CurrentValue);
        }

        [Test]
        public void SpeedWriteUpdatesDropdown()
        {
            var transport = window.AddTransport(10f, 30f);

            transport.Speed.Value = 2f;

            Assert.AreEqual("2x", transport.Root.Q<DropdownField>("speed").value);
        }

        [Test]
        public void LoopWriteUpdatesButtonSelection()
        {
            var transport = window.AddTransport(10f, 30f);

            transport.IsLooping.Value = true;

            Assert.IsTrue(transport.Root.Q<Button>("loop").ClassListContains("uitkimgui-part__row-button--selected"));
        }
    }
}
