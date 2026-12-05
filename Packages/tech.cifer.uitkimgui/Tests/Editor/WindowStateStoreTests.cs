using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace UitkImgui.Tests
{
    public sealed class WindowStateStoreTests
    {
        private string filePath;

        [SetUp]
        public void SetUp()
        {
            filePath = Path.Combine(Path.GetTempPath(), "UitkImguiTests", Guid.NewGuid() + ".json");
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(filePath);
        }

        [Test]
        public void NextStoreRestoresChangedBoundsAndVisibility()
        {
            using (var firstWindow = new UIWindow("Camera", "Exposure", 0))
            {
                using (var firstStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
                {
                    firstStore.Attach(firstWindow);
                    firstWindow.SetBounds(new Rect(30f, 40f, 300f, 200f));
                    firstWindow.IsVisible.Value = false;
                }
            }

            using (var secondWindow = new UIWindow("Camera", "Exposure", 0))
            using (var secondStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                secondStore.Attach(secondWindow);

                Assert.AreEqual(new Rect(30f, 40f, 300f, 200f), secondWindow.Bounds, "位置と大きさが復元されない");
                Assert.IsFalse(secondWindow.IsVisible.Value, "表示状態が復元されない");
            }
        }

        [Test]
        public void NextStoreRestoresChangesMadeOnlyWithSetBounds()
        {
            using (var firstWindow = new UIWindow("Camera", "Exposure", 0))
            using (var firstStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                firstStore.Attach(firstWindow);
                firstWindow.SetBounds(new Rect(30f, 40f, 300f, 200f));
            }

            using (var secondWindow = new UIWindow("Camera", "Exposure", 0))
            using (var secondStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                secondStore.Attach(secondWindow);

                Assert.AreEqual(new Rect(30f, 40f, 300f, 200f), secondWindow.Bounds, "SetBounds の変更が保存されていない");
            }
        }

        [Test]
        public void SetDefaultVisibleKeepsRestoredVisibility()
        {
            using (var firstWindow = new UIWindow("Camera", "Exposure", 0))
            using (var firstStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                firstStore.Attach(firstWindow);
                firstWindow.IsVisible.Value = false;
            }

            using (var secondWindow = new UIWindow("Camera", "Exposure", 0))
            using (var secondStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                secondStore.Attach(secondWindow);
                secondWindow.SetDefaultVisible(true);

                Assert.IsFalse(secondWindow.IsVisible.Value, "保存した状態が、既定の開閉で上書きされた");
            }
        }

        [Test]
        public void SetDefaultVisibleAppliesWithoutSavedState()
        {
            using var window = new UIWindow("Camera", "Exposure", 0);
            using var store = new WindowStateStore(filePath, TimeSpan.FromSeconds(60));
            store.Attach(window);

            window.SetDefaultVisible(false);

            Assert.IsFalse(window.IsVisible.Value, "保存した状態がないのに、既定の開閉が反映されない");
        }

        [Test]
        public void SetDefaultVisibleIsNotSaved()
        {
            using (var firstWindow = new UIWindow("Camera", "Exposure", 0))
            using (var firstStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                firstStore.Attach(firstWindow);
                firstWindow.SetDefaultVisible(false);
            }

            using (var secondWindow = new UIWindow("Camera", "Exposure", 0))
            using (var secondStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                secondStore.Attach(secondWindow);

                Assert.IsTrue(secondWindow.IsVisible.Value, "既定の開閉が保存された");
            }
        }

        [Test]
        public void SetDefaultVisibleAppliesAfterOnlyBoundsAreSaved()
        {
            var bounds = new Rect(30f, 40f, 300f, 200f);
            using (var firstWindow = new UIWindow("Camera", "Exposure", 0))
            using (var firstStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                firstStore.Attach(firstWindow);
                firstWindow.SetBounds(bounds);
                firstWindow.SetDefaultVisible(false);
            }

            using (var secondWindow = new UIWindow("Camera", "Exposure", 0))
            using (var secondStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                secondStore.Attach(secondWindow);
                secondWindow.SetDefaultVisible(false);

                Assert.AreEqual(bounds, secondWindow.Bounds, "位置と大きさが戻らない");
                Assert.IsFalse(secondWindow.IsVisible.Value, "位置と大きさの保存だけで、既定の開閉が効かなくなった");
            }
        }

        [Test]
        public void VisibilityChangedAfterDefaultIsSaved()
        {
            using (var firstWindow = new UIWindow("Camera", "Exposure", 0))
            using (var firstStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                firstStore.Attach(firstWindow);
                firstWindow.SetDefaultVisible(true);
                firstWindow.IsVisible.Value = false;
            }

            using (var secondWindow = new UIWindow("Camera", "Exposure", 0))
            using (var secondStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                secondStore.Attach(secondWindow);

                Assert.IsFalse(secondWindow.IsVisible.Value, "既定の開閉のあとの変更が保存されない");
            }
        }

        [Test]
        public void SetDefaultVisibleAppliesOnlyOnce()
        {
            using var window = new UIWindow("Camera", "Exposure", 0);
            window.SetDefaultVisible(false);
            window.IsVisible.Value = true;

            window.SetDefaultVisible(false);

            Assert.IsTrue(window.IsVisible.Value, "2 回目の呼び出しで、開閉が戻った");
        }

        [Test]
        public void SetDefaultVisibleKeepsVisibilityChosenByUser()
        {
            using var window = new UIWindow("Camera", "Exposure", 0);
            window.SetDecidedVisibility(false);

            window.SetDefaultVisible(true);

            Assert.IsFalse(window.IsVisible.Value, "ユーザが閉じた窓が、既定の開閉で開いた");
        }

        [Test]
        public void SavesOnlyAfterDelayFromLastChange()
        {
            using var window = new UIWindow("Camera", "Exposure", 0);
            using var store = new WindowStateStore(filePath, TimeSpan.FromSeconds(60));
            store.Attach(window);
            window.IsVisible.Value = false;

            store.Tick(Time.realtimeSinceStartupAsDouble);
            Assert.IsFalse(File.Exists(filePath), "待ち時間の前に保存した");

            store.Tick(Time.realtimeSinceStartupAsDouble + 61d);
            Assert.IsTrue(File.Exists(filePath), "待ち時間が過ぎても保存しない");
        }

        [Test]
        public void DoesNotRestoreStateOfOtherKey()
        {
            using (var firstWindow = new UIWindow("Camera", "Exposure", 0))
            using (var firstStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                firstStore.Attach(firstWindow);
                firstWindow.IsVisible.Value = false;
            }

            using (var otherWindow = new UIWindow("Camera", "Focus", 0))
            using (var secondStore = new WindowStateStore(filePath, TimeSpan.FromSeconds(60)))
            {
                secondStore.Attach(otherWindow);

                Assert.IsTrue(otherWindow.IsVisible.Value);
            }
        }
    }
}
