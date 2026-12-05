using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace UitkImgui.Tests
{
    public class UiValueTests
    {
        [Test]
        public void SettingSameValueDoesNotNotify()
        {
            var value = new UiValue<int>(1);
            var received = new List<int>();
            value.Changed += received.Add;

            value.Value = 1;
            value.Value = 2;

            CollectionAssert.AreEqual(new[] { 2 }, received);
        }

        [Test]
        public void SubscribeSendsCurrentValueAndLaterChanges()
        {
            var value = new UiValue<int>(1);
            var received = new List<int>();

            value.Subscribe(received.Add);
            value.Value = 2;

            CollectionAssert.AreEqual(new[] { 1, 2 }, received);
        }

        [Test]
        public void SetValueWithoutNotifyChangesOnlyValue()
        {
            var value = new UiValue<int>(1);
            var received = new List<int>();
            value.Changed += received.Add;

            value.SetValueWithoutNotify(2);

            Assert.AreEqual(2, value.Value);
            CollectionAssert.IsEmpty(received);
        }

        [Test]
        public void DisposingSubscriptionRemovesOnlyThatRegistrationOnce()
        {
            var value = new UiValue<int>();
            var received = new List<int>();
            Action<int> listener = received.Add;
            var first = value.Subscribe(listener);
            value.Subscribe(listener);
            received.Clear();

            first.Dispose();
            first.Dispose();
            value.Value = 1;

            CollectionAssert.AreEqual(new[] { 1 }, received);
        }

        [Test]
        public void DisposeRemovesAllListeners()
        {
            var value = new UiValue<int>();
            var received = new List<int>();
            value.Changed += received.Add;

            value.Dispose();
            value.Value = 1;

            CollectionAssert.IsEmpty(received);
        }

        [Test]
        public void ExceptionInListenerDoesNotStopOthers()
        {
            var value = new UiValue<int>();
            var received = new List<int>();
            value.Changed += _ => throw new InvalidOperationException("listener failed");
            value.Changed += received.Add;
            LogAssert.Expect(LogType.Exception, new Regex("listener failed"));

            value.Value = 1;

            CollectionAssert.AreEqual(new[] { 1 }, received);
        }

        [Test]
        public void ListenerCanRemoveItselfWhileNotified()
        {
            var value = new UiValue<int>();
            var received = new List<int>();
            IDisposable subscription = null;
            subscription = value.Subscribe(_ => subscription?.Dispose());
            value.Changed += received.Add;

            value.Value = 1;
            value.Value = 2;

            CollectionAssert.AreEqual(new[] { 1, 2 }, received);
        }

        [Test]
        public void ValueSetWhileNotifiedLeavesEveryListenerWithTheLatest()
        {
            var value = new UiValue<int>();
            var received = new List<int>();
            value.Changed += number => value.Value = Mathf.Min(number, 10);
            value.Changed += received.Add;

            value.Value = 100;

            CollectionAssert.AreEqual(new[] { 10 }, received);
        }

        [Test]
        public void DisposableBagDisposesItemsAndLaterAdditions()
        {
            var value = new UiValue<int>();
            var received = new List<int>();
            var bag = new DisposableBag();
            bag.Add(value.Subscribe(received.Add));

            bag.Dispose();
            bag.Add(value.Subscribe(received.Add));
            received.Clear();
            value.Value = 1;

            CollectionAssert.IsEmpty(received);
        }
    }
}
