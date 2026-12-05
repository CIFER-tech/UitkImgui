using System.Collections.Generic;
using NUnit.Framework;

namespace UitkImgui.Tests
{
    public sealed class BindableTests
    {
        [Test]
        public void FixedValueEmitsOnSubscribe()
        {
            Bindable<int> bindable = 5;
            var received = new List<int>();

            bindable.Subscribe(received.Add);

            CollectionAssert.AreEqual(new[] { 5 }, received);
        }

        [Test]
        public void UiValueEmitsCurrentValueAndLaterChanges()
        {
            var property = new UiValue<string>("a");
            Bindable<string> bindable = property;
            var received = new List<string>();

            bindable.Subscribe(received.Add);
            property.Value = "b";

            CollectionAssert.AreEqual(new[] { "a", "b" }, received);
        }
    }
}
