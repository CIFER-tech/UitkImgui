using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class PartTests
    {
        private UIWindow window;

        [SetUp]
        public void SetUp()
        {
            window = new UIWindow("Test", "Parts", 0);
        }

        [TearDown]
        public void TearDown()
        {
            window.Dispose();
        }

        [Test]
        public void Label_の文字を変えると_Current_も変わる()
        {
            var text = new ReactiveProperty<string>("before");
            var label = window.AddLabel(text);

            text.Value = "after";

            Assert.AreEqual("after", label.Current.CurrentValue);
            Assert.AreEqual("after", label.Root.Q<Label>("label").text);
        }

        [Test]
        public void Toggle_の_Current_は_ON_か_OFF()
        {
            var toggle = window.AddToggle("Flag");

            Assert.AreEqual("OFF", toggle.Current.CurrentValue);
            toggle.Value.Value = true;
            Assert.AreEqual("ON", toggle.Current.CurrentValue);
        }

        [Test]
        public void Slider_の値を書くと_UI_と_Current_に反映される()
        {
            var slider = window.AddSlider("Value", 0f, 100f, 50f);

            slider.Value.Value = 25f;

            Assert.AreEqual(25f, slider.Root.Q<Slider>("input").value, "Value が UI に反映されない");
            Assert.AreEqual("25", slider.Current.CurrentValue);
        }

        [Test]
        public void Slider_の_Value_を範囲の外へ直接書いても範囲に収まる()
        {
            var slider = window.AddSlider("Value", 0f, 10f, 5f);

            slider.Value.Value = 100f;

            Assert.AreEqual(10f, slider.Value.Value);
            Assert.AreEqual("10", slider.Current.CurrentValue);
        }

        [Test]
        public void Slider_の最大を後から変えられる()
        {
            var max = new ReactiveProperty<float>(10f);
            var slider = window.AddSlider("Value", 0f, max, 5f);

            max.Value = 200f;

            Assert.AreEqual(200f, slider.Root.Q<Slider>("input").highValue);
        }

        [Test]
        public void Slider_の初期値が範囲の外なら_Value_も範囲に収まる()
        {
            var slider = window.AddSlider("Value", 0f, 10f, 50f);

            Assert.AreEqual(10f, slider.Value.Value, "UI だけが範囲に収まり、Value が範囲の外に残っている");
        }

        [Test]
        public void Dropdown_の_Value_は番号で_Current_は選んだ名前()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "OptionA", "OptionB" });

            dropdown.Value.Value = 1;

            Assert.AreEqual("OptionB", dropdown.Current.CurrentValue);
        }

        [Test]
        public void Dropdown_の選択肢を後から変えると_Current_も変わる()
        {
            var options = new ReactiveProperty<IReadOnlyList<string>>(new[] { "A", "B" });
            var dropdown = window.AddDropdown("Mode", options, 1);

            options.Value = new[] { "A", "Renamed" };

            Assert.AreEqual("Renamed", dropdown.Current.CurrentValue);
        }

        [Test]
        public void SelectButtons_の_Current_は選んだ名前()
        {
            var buttons = window.AddSelectButtons("Mode", new[] { "A", "B", "C" });

            buttons.Value.Value = 2;

            Assert.AreEqual("C", buttons.Current.CurrentValue);
        }

        [Test]
        public void MultiSelectButtons_の_Current_は選んだ名前の一覧()
        {
            var buttons = window.AddMultiSelectButtons("Mode", new[] { "A", "B", "C" });

            buttons.Value.Value = new[] { 0, 2 };

            CollectionAssert.AreEqual(new[] { "A", "C" }, buttons.Current.CurrentValue);
        }

        [Test]
        public void MultiToggle_の各値を変えると_Current_にオンの名前が並ぶ()
        {
            var toggles = window.AddMultiToggle("Flags", new[] { "A", "B", "C" });

            toggles.Values[1].Value = true;

            CollectionAssert.AreEqual(new[] { "B" }, toggles.Current.CurrentValue);
        }

        [Test]
        public void MultiToggle_の選択肢が減ると_Values_も減る()
        {
            var names = new ReactiveProperty<IReadOnlyList<string>>(new[] { "A", "B", "C" });
            var toggles = window.AddMultiToggle("Flags", names);

            names.Value = new[] { "A" };

            Assert.AreEqual(1, toggles.Values.Count);
        }

        [Test]
        public void Radio_の_Current_は選んだ名前()
        {
            var radio = window.AddRadio("Mode", new[] { "A", "B" }, 1);

            Assert.AreEqual("B", radio.Current.CurrentValue);
        }

        [Test]
        public void MultiDropdown_の_Current_は選んだ名前の一覧()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B", "C" });

            dropdown.Value.Value = new[] { 1 };

            CollectionAssert.AreEqual(new[] { "B" }, dropdown.Current.CurrentValue);
        }

        [Test]
        public void MultiDropdown_は一覧を開くと窓の直下へ移り_閉じるとパーツへ戻る()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var list = dropdown.Root.Q("list");

            dropdown.ToggleList();
            Assert.AreSame(window.Root, list.parent, "開いた一覧が、窓の直下にない");

            dropdown.ToggleList();
            Assert.AreSame(dropdown.Root, list.parent, "閉じた一覧が、パーツへ戻っていない");
        }

        [Test]
        public void MultiDropdown_は一覧を開くと背景の板を敷き_閉じると外す()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var searchRoot = window.Root.parent ?? window.Root;

            dropdown.ToggleList();
            var backdrop = searchRoot.Q(className: MultiDropdownPart.BackdropClass);
            Assert.IsNotNull(backdrop, "開いたのに、背景の板がない");
            Assert.AreEqual(PickingMode.Position, backdrop.pickingMode, "板が押せない");

            dropdown.ToggleList();
            Assert.IsNull(searchRoot.Q(className: MultiDropdownPart.BackdropClass), "閉じたのに、板が残っている");
        }

        [Test]
        public void MultiDropdown_は窓が親の下にあるとき_板を窓の直前に敷く()
        {
            var layer = new VisualElement();
            layer.Add(window.Root);
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });

            dropdown.ToggleList();
            var backdrop = layer.Q(className: MultiDropdownPart.BackdropClass);
            Assert.IsNotNull(backdrop, "開いたのに、背景の板がない");
            Assert.AreEqual(layer.IndexOf(window.Root) - 1, layer.IndexOf(backdrop), "板が、窓の直前にない");

            dropdown.ToggleList();
            Assert.IsNull(layer.Q(className: MultiDropdownPart.BackdropClass), "閉じたのに、板が残っている");
        }

        [Test]
        public void MultiDropdown_は一覧を開いたまま破棄すると_背景の板も外す()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var searchRoot = window.Root.parent ?? window.Root;
            dropdown.ToggleList();

            dropdown.Dispose();

            Assert.IsNull(searchRoot.Q(className: MultiDropdownPart.BackdropClass), "破棄したのに、板が残っている");
        }

        [Test]
        public void MultiDropdown_は_Visible_を_false_にすると一覧を閉じる()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var list = dropdown.Root.Q("list");
            dropdown.ToggleList();

            dropdown.Visible.Value = false;

            Assert.AreSame(dropdown.Root, list.parent, "非表示にしたのに、一覧が窓の直下に残っている");
        }

        [Test]
        public void MultiDropdown_は一覧を開いたまま破棄すると_一覧をパーツへ戻す()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var list = dropdown.Root.Q("list");
            dropdown.ToggleList();

            dropdown.Dispose();

            Assert.AreSame(dropdown.Root, list.parent, "破棄したのに、一覧が窓の直下に残っている");
        }

        [Test]
        public void MultiDropdown_は_Interactable_を_false_にすると一覧を閉じる()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var list = dropdown.Root.Q("list");
            dropdown.ToggleList();

            dropdown.Interactable.Value = false;

            Assert.AreSame(dropdown.Root, list.parent, "無効にしたのに、一覧が窓の直下に残っている");
        }

        [Test]
        public void MultiSelectButtons_の選択肢が減ると_なくなった番号を選択から外す()
        {
            var names = new ReactiveProperty<IReadOnlyList<string>>(new[] { "A", "B", "C" });
            var buttons = window.AddMultiSelectButtons("Mode", names);
            buttons.Value.Value = new[] { 0, 2 };

            names.Value = new[] { "A", "B" };

            CollectionAssert.AreEqual(new[] { 0 }, buttons.Value.Value);
            CollectionAssert.AreEqual(new[] { "A" }, buttons.Current.CurrentValue);
        }

        [Test]
        public void MultiSelectButtons_の選択肢が空のあいだは選択を消さない()
        {
            var names = new ReactiveProperty<IReadOnlyList<string>>(new string[0]);
            var buttons = window.AddMultiSelectButtons("Mode", names);
            buttons.Value.Value = new[] { 1 };

            names.Value = new[] { "A", "B", "C" };

            CollectionAssert.AreEqual(new[] { 1 }, buttons.Value.Value, "選択肢が入る前に選択が消えている");
            CollectionAssert.AreEqual(new[] { "B" }, buttons.Current.CurrentValue);
        }

        [Test]
        public void Dropdown_の選択肢が減ると_Value_を最後の番号へ収める()
        {
            var options = new ReactiveProperty<IReadOnlyList<string>>(new[] { "A", "B", "C" });
            var dropdown = window.AddDropdown("Mode", options, 2);

            options.Value = new[] { "A", "B" };

            Assert.AreEqual(1, dropdown.Value.Value);
            Assert.AreEqual("B", dropdown.Current.CurrentValue);
        }

        [Test]
        public void Visible_を_false_にするとパーツが非表示になる()
        {
            var label = window.AddLabel("text");

            label.Visible.Value = false;

            Assert.AreEqual(DisplayStyle.None, label.Root.style.display.value);
        }
    }
}
