using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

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
        public void RecordButtonCompletesOnNextClick()
        {
            var button = window.AddRecordButton();
            var awaiter = button.OnClickAsync().GetAwaiter();
            Assert.IsFalse(awaiter.IsCompleted, "押す前に終わった");

            button.Click();

            Assert.IsTrue(awaiter.IsCompleted, "押しても終わらない");
            awaiter.GetResult();
        }

        [Test]
        public void DisposingRecordButtonCancels()
        {
            var button = window.AddRecordButton();
            var awaiter = button.OnClickAsync().GetAwaiter();

            button.Dispose();

            Assert.Catch<OperationCanceledException>(() => awaiter.GetResult(), "破棄してもキャンセルにならない");
        }

        [Test]
        public void TransportCompletesOnNextRecordClick()
        {
            var transport = window.AddTransport(10f, 30f);
            var awaiter = transport.OnRecordClickAsync().GetAwaiter();
            Assert.IsFalse(awaiter.IsCompleted, "押す前に終わった");

            transport.ClickRecord();

            Assert.IsTrue(awaiter.IsCompleted, "押しても終わらない");
            awaiter.GetResult();
        }

        [Test]
        public void DisposingTransportCancelsRecordClickWait()
        {
            var transport = window.AddTransport(10f, 30f);
            var awaiter = transport.OnRecordClickAsync().GetAwaiter();

            transport.Dispose();

            Assert.Catch<OperationCanceledException>(() => awaiter.GetResult(), "破棄してもキャンセルにならない");
        }

        [Test]
        public void ThrowingHandlerDoesNotStopLaterHandlers()
        {
            var button = window.AddButton("Run");
            button.Clicked += () => throw new InvalidOperationException("boom");
            var awaiter = button.OnClickAsync().GetAwaiter();
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            button.Click();

            Assert.IsTrue(awaiter.IsCompleted, "先のハンドラの例外で、待機が終わらない");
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
        public void CancellingFromOtherThreadDoesNotWaitForMainThread()
        {
            using var cancellation = new CancellationTokenSource();
            var button = window.AddButton("Run");
            var awaiter = button.OnClickAsync(cancellation.Token).GetAwaiter();

            var isCancelReturned = Task.Run(cancellation.Cancel).Wait(1000);

            Assert.IsTrue(isCancelReturned, "取り消し元のスレッドが、メインスレッドを待っている");
            button.Click();
            Assert.Catch<OperationCanceledException>(() => awaiter.GetResult(), "取り消したあとの押下が、成功になる");
        }

        [Test]
        public void CancellingTokenCancels()
        {
            using var cancellation = new CancellationTokenSource();
            var button = window.AddButton("Run");
            var awaiter = button.OnClickAsync(cancellation.Token).GetAwaiter();

            cancellation.Cancel();

            var exception = Assert.Catch<OperationCanceledException>(() => awaiter.GetResult());
            Assert.AreEqual(cancellation.Token, exception.CancellationToken, "どのトークンの取り消しかが分からない");
        }

        [Test]
        public void AddingPartInCancelledContinuationThrowsAndDisposesPart()
        {
            var title = new UiValue<string>("before");
            var added = new LabelPart(title);
            Exception thrown = null;
            var awaiter = window.AddButton("Run").OnClickAsync().GetAwaiter();
            awaiter.OnCompleted(() => thrown = Assert.Catch(() => ((IPartContainer)window).Place(added)));
            window.AddLabel("last");

            window.Dispose();
            title.Value = "after";

            Assert.IsInstanceOf<ObjectDisposedException>(thrown, "破棄中の窓にパーツを足せる");
            Assert.AreEqual("before", added.Label.Value, "破棄中に足したパーツの購読が残っている");
        }

        [Test]
        public void BindableFromNullIsDefault()
        {
            Assert.DoesNotThrow(() => window.AddLabel(Bindable<string>.From(null)));
        }
    }
}
