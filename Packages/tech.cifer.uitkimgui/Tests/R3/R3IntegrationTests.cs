using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UitkImgui;
using UitkImgui.R3;
using UnityEngine;

// UitkImgui の外の名前空間に置き、利用側と同じ条件で、本体と R3 の Add 系が曖昧にならないことを、コンパイルで確かめる
namespace UitkImguiR3Tests
{
    public sealed class R3IntegrationTests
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
        public void ToBindableFollowsReactiveProperty()
        {
            using var property = new ReactiveProperty<string>("a");
            Bindable<string> bindable = property.ToBindable();
            var received = new List<string>();

            using var subscription = bindable.Subscribe(received.Add);
            property.Value = "b";

            CollectionAssert.AreEqual(new[] { "a", "b" }, received);
        }

        [Test]
        public void ToBindableTreatsNullAsDefault()
        {
            ReactiveProperty<string> property = null;

            Assert.DoesNotThrow(() => window.AddLabel(property));
        }

        [Test]
        public void AsObservableSendsCurrentValueAndChanges()
        {
            var value = new UiValue<int>(1);
            var received = new List<int>();

            using var subscription = value.AsObservable().Subscribe(received.Add);
            value.Value = 2;

            CollectionAssert.AreEqual(new[] { 1, 2 }, received);
        }

        [Test]
        public void ToReactivePropertySynchronizesBothWays()
        {
            var value = new UiValue<int>(1);
            using var property = value.ToReactiveProperty();

            value.Value = 2;
            Assert.AreEqual(2, property.Value, "UiValue から反映されない");

            property.Value = 3;
            Assert.AreEqual(3, value.Value, "ReactiveProperty から反映されない");
        }

        [Test]
        public void ToReactivePropertyShowsValueClampedByPart()
        {
            var slider = window.AddSlider("Value", 0f, 100f, 50f);
            using var property = slider.Value.ToReactiveProperty();

            property.Value = 200f;

            Assert.AreEqual(100f, property.Value);
        }

        [Test]
        public void LaterSubscriberOfReactivePropertyReceivesOnlyClampedValue()
        {
            var slider = window.AddSlider("Value", 0f, 100f, 50f);
            using var property = slider.Value.ToReactiveProperty();
            var received = new List<float>();
            using var subscription = property.Subscribe(received.Add);

            property.Value = 200f;

            CollectionAssert.AreEqual(new[] { 50f, 100f }, received);
        }

        [Test]
        public void DisposingReactivePropertyStopsSynchronization()
        {
            var value = new UiValue<int>(1);
            var property = value.ToReactiveProperty();

            property.Dispose();

            Assert.DoesNotThrow(() => value.Value = 2);
        }

        [Test]
        public void ButtonOnClickAsObservable()
        {
            var button = window.AddButton("Run");
            var clickCount = 0;
            var subscription = button.OnClickAsObservable().Subscribe(_ => clickCount++);

            button.Click();
            subscription.Dispose();
            button.Click();

            Assert.AreEqual(1, clickCount);
        }

        [Test]
        public void RecordButtonOnClickAsObservable()
        {
            var button = window.AddRecordButton();
            var clickCount = 0;
            var subscription = button.OnClickAsObservable().Subscribe(_ => clickCount++);

            button.Click();
            subscription.Dispose();
            button.Click();

            Assert.AreEqual(1, clickCount, "押下が通知されないか、購読を外したあとも通知される");
        }

        [Test]
        public void TransportOnRecordClickAsObservable()
        {
            var transport = window.AddTransport(10f, 30f);
            var clickCount = 0;
            var subscription = transport.OnRecordClickAsObservable().Subscribe(_ => clickCount++);

            transport.ClickRecord();
            subscription.Dispose();
            transport.ClickRecord();

            Assert.AreEqual(1, clickCount, "押下が通知されないか、購読を外したあとも通知される");
        }

        [Test]
        public void ButtonRowOnClickAsObservable()
        {
            var row = window.AddButtonRow(new[] { "A", "B" });
            var clicked = new List<int>();
            using var subscription = row.OnClickAsObservable().Subscribe(clicked.Add);

            row.OnButtonClicked(1, "B");

            CollectionAssert.AreEqual(new[] { 1 }, clicked);
        }

        [Test]
        public void AddAcceptsReactivePropertyMixedWithOtherValues()
        {
            using var label = new ReactiveProperty<string>("before");
            using var max = new ReactiveProperty<float>(10f);
            using var names = new ReactiveProperty<IReadOnlyList<string>>(new[] { "A" });
            var min = new UiValue<float>(0f);

            var slider = window.AddSlider(label, min, max, 5f);
            var dropdown = window.AddDropdown("Mode", names);
            label.Value = "after";
            max.Value = 3f;
            names.Value = new[] { "B" };

            Assert.AreEqual("after", slider.Label.Value, "見出し");
            Assert.AreEqual(3f, slider.Value.Value, "最大");
            Assert.AreEqual("B", dropdown.Current.Value, "選択肢");
        }

        [Test]
        public void CallsWithoutReactivePropertyStayUnambiguous()
        {
            var title = new UiValue<string>("Title");

            window.AddLabel("Fixed");
            window.AddLabel(title);
            window.AddSlider("Value", 0f, 100f, 50f);
            window.AddToggle("Flag");
            window.AddDropdown("Mode", new[] { "A" });
            window.AddSpace();
            window.AddSpace(4f);
            window.AddLog();
            window.AddLog(10);
            window.AddColor("Color");
            window.AddVector2("Vector");
            window.AddVector4("Vector", Vector4.one, "R", "G", "B", "A");
            window.AddTransport(10f, 30f);
        }
    }
}
