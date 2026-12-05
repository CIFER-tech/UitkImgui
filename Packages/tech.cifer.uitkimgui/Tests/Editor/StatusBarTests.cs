using System;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class StatusBarTests
    {
        private StatusBar statusBar;

        [SetUp]
        public void SetUp()
        {
            statusBar = new StatusBar();
        }

        [TearDown]
        public void TearDown()
        {
            statusBar.Dispose();
        }

        [Test]
        public void UptimeUsesTwoDigitHoursMinutesSeconds()
        {
            Assert.AreEqual("Up 01:01:01", StatusBarFormat.Uptime(3661d));
        }

        [Test]
        public void UptimeAddsHourDigitsBeyondTwentyFourHours()
        {
            Assert.AreEqual("Up 100:00:00", StatusBarFormat.Uptime(100d * 3600d));
        }

        [Test]
        public void ClockUsesHhMmSsFormat()
        {
            Assert.AreEqual("09:05:03", StatusBarFormat.Clock(new DateTime(2026, 11, 21, 9, 5, 3)));
        }

        [Test]
        public void TickUpdatesClockAndUptime()
        {
            statusBar.Tick(new DateTime(2026, 11, 21, 14, 30, 59), 125d, 0.016f);

            Assert.AreEqual("14:30:59", statusBar.Clock.Current.Value);
            Assert.AreEqual("Up 00:02:05", statusBar.Uptime.Current.Value);
        }

        [Test]
        public void ClockStillUpdatesAtMultiplesOfSixtySecondsWithoutTick()
        {
            statusBar.Tick(new DateTime(2026, 11, 21, 10, 0, 5), 0d, 0.016f);

            statusBar.Tick(new DateTime(2026, 11, 21, 10, 3, 5), 0d, 0.016f);

            Assert.AreEqual("10:03:05", statusBar.Clock.Current.Value);
        }

        [Test]
        public void FpsShowsIntegerAfterHalfSecond()
        {
            var now = new DateTime(2026, 11, 21, 14, 30, 59);

            // 2 進数で正確に足せる 0.25 秒で、0.5 秒の境目を確かめる
            statusBar.Tick(now, 0d, 0.25f);
            Assert.AreEqual("-- FPS", statusBar.Fps.Current.Value, "0.5 秒たつ前に FPS が出ている");

            statusBar.Tick(now, 0d, 0.25f);

            Assert.AreEqual("4 FPS", statusBar.Fps.Current.Value);
        }

        [Test]
        public void UserElementsFollowBuiltInElements()
        {
            var user = statusBar.AddLabel("User");

            Assert.AreEqual(3, statusBar.Root.IndexOf(user.Root), "ユーザの要素が、組み込みの 3 要素の後ろにない");
        }

        [Test]
        public void AddingPartToDisposedStatusBarThrowsAndDisposesPart()
        {
            var title = new UiValue<string>("before");
            var part = new LabelPart(title);
            statusBar.Dispose();

            Assert.Throws<ObjectDisposedException>(() => statusBar.Add(part), "破棄済みの上部バーにパーツを足せる");
            title.Value = "after";
            Assert.AreEqual("before", part.Label.Value, "渡したパーツが破棄されず、購読が残る");
        }

        [Test]
        public void AddingPlacedPartToDisposedStatusBarKeepsPart()
        {
            using var window = new UIWindow("Camera", "Focus", 0);
            var title = new UiValue<string>("before");
            var part = window.Add(new LabelPart(title));
            var parent = part.Root.parent;
            statusBar.Dispose();

            Assert.Throws<ObjectDisposedException>(() => statusBar.Add(part), "破棄済みの上部バーにパーツを足せる");
            title.Value = "after";
            Assert.AreEqual("after", part.Label.Value, "ほかの窓のパーツが破棄された");
            Assert.AreSame(parent, part.Root.parent, "ほかの窓のパーツが移された");
        }

        [Test]
        public void AddingPartPlacedInWindowThrows()
        {
            using var window = new UIWindow("Camera", "Focus", 0);
            var part = window.AddLabel("text");
            var placement = part.Root.parent;

            Assert.Throws<InvalidOperationException>(() => statusBar.Add(part), "窓のパーツを上部バーに足せる");
            Assert.AreSame(placement, part.Root.parent, "窓のパーツが移された");
        }

        [Test]
        public void BuiltInElementsHaveClassesForFixedWidth()
        {
            Assert.IsTrue(statusBar.Clock.Root.ClassListContains("uitkimgui-status-bar__clock"), "Clock");
            Assert.IsTrue(statusBar.Uptime.Root.ClassListContains("uitkimgui-status-bar__uptime"), "Uptime");
            Assert.IsTrue(statusBar.Fps.Root.ClassListContains("uitkimgui-status-bar__fps"), "FPS");
        }

        [Test]
        public void BuiltInElementsCanBeHiddenWithVisible()
        {
            statusBar.Fps.IsVisible.Value = false;

            Assert.AreEqual(DisplayStyle.None, statusBar.Fps.Root.style.display.value);
        }
    }
}
