using System.Collections.Generic;
using NUnit.Framework;
using R3;

namespace UitkImgui.Tests
{
    public sealed class BindableTests
    {
        [Test]
        public void 固定値は購読した時点で流れる()
        {
            Bindable<int> bindable = 5;
            var received = new List<int>();

            bindable.AsObservable().Subscribe(received.Add);

            CollectionAssert.AreEqual(new[] { 5 }, received);
        }

        [Test]
        public void ReactiveProperty_は現在値とその後の変更が流れる()
        {
            var property = new ReactiveProperty<string>("a");
            Bindable<string> bindable = property;
            var received = new List<string>();

            bindable.AsObservable().Subscribe(received.Add);
            property.Value = "b";

            CollectionAssert.AreEqual(new[] { "a", "b" }, received);
        }
    }
}
