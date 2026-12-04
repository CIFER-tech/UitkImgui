using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace UitkImgui.Tests
{
    public class AddToPlayModeTests
    {
        [UnityTest]
        public IEnumerator SubscriptionIsRemovedWhenOwnerIsDestroyed()
        {
            var value = new UiValue<int>();
            var received = new List<int>();
            var owner = new GameObject().AddComponent<AddToOwner>();
            value.Subscribe(received.Add).AddTo(owner);

            Object.Destroy(owner.gameObject);
            yield return null;
            value.Value = 1;

            CollectionAssert.AreEqual(new[] { 0 }, received);
        }
    }
}
