using System;
using System.Threading;
using NUnit.Framework;

namespace UitkImgui.Tests
{
    public sealed class OnClickAsyncTests
    {
        private UIWindow window;

        [SetUp]
        public void SetUp()
        {
            window = new UIWindow("Camera", "Exposure", 0);
        }

        [TearDown]
        public void TearDown()
        {
            window.Dispose();
        }

        [Test]
        public void CompletesOnNextClick()
        {
            var button = window.AddButton("Run");
            var awaiter = button.OnClickAsync().GetAwaiter();
            Assert.IsFalse(awaiter.IsCompleted, "押す前に終わった");

            button.Click();

            Assert.IsTrue(awaiter.IsCompleted, "押しても終わらない");
            awaiter.GetResult();
        }

        [Test]
        public void ButtonRowReturnsClickedIndex()
        {
            var row = window.AddButtonRow(new[] { "A", "B" });
            var awaiter = row.OnClickAsync().GetAwaiter();

            row.OnButtonClicked(1, "B");

            Assert.AreEqual(1, awaiter.GetResult());
        }

        [Test]
        public void DisposingPartCancels()
        {
            var button = window.AddButton("Run");
            var awaiter = button.OnClickAsync().GetAwaiter();

            button.Dispose();

            Assert.Catch<OperationCanceledException>(() => awaiter.GetResult());
        }

        [Test]
        public void CancellingTokenCancels()
        {
            using var cancellation = new CancellationTokenSource();
            var button = window.AddButton("Run");
            var awaiter = button.OnClickAsync(cancellation.Token).GetAwaiter();

            cancellation.Cancel();

            Assert.Catch<OperationCanceledException>(() => awaiter.GetResult());
        }
    }
}
