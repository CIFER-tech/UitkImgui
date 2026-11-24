using System.Collections.Generic;
using NUnit.Framework;
using R3;

namespace UitkImgui.Tests
{
    public sealed class LazyCurrentTests
    {
        private int formatCount;
        private int source;
        private LazyCurrent<string> current;

        [SetUp]
        public void SetUp()
        {
            formatCount = 0;
            source = 0;
            current = new LazyCurrent<string>();
            current.BindFormat(() =>
            {
                formatCount++;
                return "v" + source;
            });
        }

        [TearDown]
        public void TearDown()
        {
            current.Dispose();
        }

        [Test]
        public void NobodyReadingDoesNotFormat()
        {
            source = 1;
            current.MarkStale();
            source = 2;
            current.MarkStale();

            Assert.AreEqual(0, formatCount, "読まれていないのに整形した");
        }

        [Test]
        public void ReadingFormatsOnceWithLatestValue()
        {
            source = 1;
            current.MarkStale();
            source = 2;
            current.MarkStale();

            Assert.AreEqual("v2", current.CurrentValue);
            Assert.AreEqual("v2", current.CurrentValue);
            Assert.AreEqual(1, formatCount, "読むたびに整形している");
        }

        [Test]
        public void SubscriberGetsCurrentValueAndEveryChange()
        {
            var received = new List<string>();
            source = 1;
            current.MarkStale();

            using var subscription = current.Subscribe(received.Add);
            source = 2;
            current.MarkStale();

            CollectionAssert.AreEqual(new[] { "v1", "v2" }, received);
        }

        [Test]
        public void SameFormattedValueIsNotNotifiedAgain()
        {
            var received = new List<string>();
            using var subscription = current.Subscribe(received.Add);

            current.MarkStale();
            current.MarkStale();

            CollectionAssert.AreEqual(new[] { "v0" }, received);
        }

        [Test]
        public void UnsubscribingStopsFormatting()
        {
            var subscription = current.Subscribe(_ => { });
            subscription.Dispose();
            var countAfterUnsubscribe = formatCount;

            source = 5;
            current.MarkStale();

            Assert.AreEqual(countAfterUnsubscribe, formatCount, "購読を外したあとも整形している");
        }

        [Test]
        public void SetOverridesStaleValue()
        {
            current.MarkStale();
            current.Set("manual");

            Assert.AreEqual("manual", current.CurrentValue);
            Assert.AreEqual(0, formatCount);
        }
    }
}
