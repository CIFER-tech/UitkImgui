using System;
using NUnit.Framework;
using R3;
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
        public void 稼働時間は_時_分_秒_の_2_桁で表す()
        {
            Assert.AreEqual("Up 01:01:01", StatusBarFormat.Uptime(3661d));
        }

        [Test]
        public void 稼働時間は_24_時間を超えても時間の桁を増やす()
        {
            Assert.AreEqual("Up 100:00:00", StatusBarFormat.Uptime(100d * 3600d));
        }

        [Test]
        public void 時刻は_HH_mm_ss_で表す()
        {
            Assert.AreEqual("09:05:03", StatusBarFormat.Clock(new DateTime(2026, 11, 21, 9, 5, 3)));
        }

        [Test]
        public void Tick_は時刻と稼働時間を更新する()
        {
            statusBar.Tick(new DateTime(2026, 11, 21, 14, 30, 59), 125d, 0.016f);

            Assert.AreEqual("14:30:59", statusBar.Clock.Current.CurrentValue);
            Assert.AreEqual("Up 00:02:05", statusBar.Uptime.Current.CurrentValue);
        }

        [Test]
        public void 時刻は_60_秒の倍数のあいだ_Tick_がなくても更新する()
        {
            statusBar.Tick(new DateTime(2026, 11, 21, 10, 0, 5), 0d, 0.016f);

            statusBar.Tick(new DateTime(2026, 11, 21, 10, 3, 5), 0d, 0.016f);

            Assert.AreEqual("10:03:05", statusBar.Clock.Current.CurrentValue);
        }

        [Test]
        public void FPS_は_0_5_秒たってから整数で出す()
        {
            var now = new DateTime(2026, 11, 21, 14, 30, 59);

            // 2 進数で正確に足せる 0.25 秒で、0.5 秒の境目を確かめる
            statusBar.Tick(now, 0d, 0.25f);
            Assert.AreEqual("-- FPS", statusBar.Fps.Current.CurrentValue, "0.5 秒たつ前に FPS が出ている");

            statusBar.Tick(now, 0d, 0.25f);

            Assert.AreEqual("4 FPS", statusBar.Fps.Current.CurrentValue);
        }

        [Test]
        public void ユーザの要素は組み込みの要素の後ろへ並ぶ()
        {
            var user = statusBar.AddLabel("User");

            Assert.AreEqual(3, statusBar.Root.IndexOf(user.Root), "ユーザの要素が、組み込みの 3 要素の後ろにない");
        }

        [Test]
        public void 組み込みの要素は_Visible_で消せる()
        {
            statusBar.Fps.Visible.Value = false;

            Assert.AreEqual(DisplayStyle.None, statusBar.Fps.Root.style.display.value);
        }
    }
}
