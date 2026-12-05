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
        public void LabelTextChangeUpdatesCurrent()
        {
            var text = new ReactiveProperty<string>("before");
            var label = window.AddLabel(text);

            text.Value = "after";

            Assert.AreEqual("after", label.Current.CurrentValue);
            Assert.AreEqual("after", label.Root.Q<Label>("label").text);
        }

        [Test]
        public void ToggleCurrentIsOnOrOff()
        {
            var toggle = window.AddToggle("Flag");

            Assert.AreEqual("OFF", toggle.Current.CurrentValue);
            toggle.Value.Value = true;
            Assert.AreEqual("ON", toggle.Current.CurrentValue);
        }

        [Test]
        public void SliderValueWriteUpdatesUiAndCurrent()
        {
            var slider = window.AddSlider("Value", 0f, 100f, 50f);

            slider.Value.Value = 25f;

            Assert.AreEqual(25f, slider.Root.Q<Slider>("input").value, "Value が UI に反映されない");
            Assert.AreEqual("25", slider.Current.CurrentValue);
        }

        [Test]
        public void SliderValueWrittenOutsideRangeIsClamped()
        {
            var slider = window.AddSlider("Value", 0f, 10f, 5f);

            slider.Value.Value = 100f;

            Assert.AreEqual(10f, slider.Value.Value);
            Assert.AreEqual("10", slider.Current.CurrentValue);
        }

        [Test]
        public void SliderMaxCanChangeLater()
        {
            var max = new ReactiveProperty<float>(10f);
            var slider = window.AddSlider("Value", 0f, max, 5f);

            max.Value = 200f;

            Assert.AreEqual(200f, slider.Root.Q<Slider>("input").highValue);
        }

        [Test]
        public void SliderInitialValueOutsideRangeIsClamped()
        {
            var slider = window.AddSlider("Value", 0f, 10f, 50f);

            Assert.AreEqual(10f, slider.Value.Value, "UI だけが範囲に収まり、Value が範囲の外に残っている");
        }

        [Test]
        public void DropdownValueIsIndexAndCurrentIsSelectedName()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "OptionA", "OptionB" });

            dropdown.Value.Value = 1;

            Assert.AreEqual("OptionB", dropdown.Current.CurrentValue);
        }

        [Test]
        public void DropdownOptionChangeUpdatesCurrent()
        {
            var options = new ReactiveProperty<IReadOnlyList<string>>(new[] { "A", "B" });
            var dropdown = window.AddDropdown("Mode", options, 1);

            options.Value = new[] { "A", "Renamed" };

            Assert.AreEqual("Renamed", dropdown.Current.CurrentValue);
        }

        [Test]
        public void DropdownSelectByName()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "A", "B" });

            dropdown.Select("B");

            Assert.AreEqual(1, dropdown.Value.Value);
            Assert.AreEqual("B", dropdown.Current.CurrentValue);
        }

        [Test]
        public void DropdownSelectUnknownNameKeepsSelection()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "A", "B" }, 1);

            dropdown.Select("Z");

            Assert.AreEqual(1, dropdown.Value.Value);
        }

        [Test]
        public void DropdownReplaceOptionsNotifiesOnlyFinalSelection()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "A", "B" }, 1);
            var values = new List<int>();
            var names = new List<string>();
            dropdown.Value.Skip(1).Subscribe(values.Add);
            dropdown.Current.Skip(1).Subscribe(names.Add);

            dropdown.ReplaceOptions(new[] { "C", "D", "E" }, 2);

            CollectionAssert.AreEqual(new[] { 2 }, values, "途中の番号が通知された");
            CollectionAssert.AreEqual(new[] { "E" }, names, "途中の名前が通知された");
        }

        [Test]
        public void DropdownOptionChangeInsideReplaceNotificationKeepsSelection()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "A", "B" });
            dropdown.Value.Skip(1).Where(index => index == 2).Subscribe(_ =>
            {
                dropdown.Value.Value = 0;
                dropdown.Options.Value = new[] { "F", "G", "H" };
            });

            dropdown.ReplaceOptions(new[] { "C", "D", "E" }, 2);

            Assert.AreEqual(0, dropdown.Value.Value, "購読者が選んだ番号が、ReplaceOptions の番号で上書きされた");
        }

        [Test]
        public void DropdownFailedReplaceOptionsKeepsLaterSelection()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "A", "B", "C" });
            Assert.Throws<System.ArgumentNullException>(() => dropdown.ReplaceOptions(null, 0));
            dropdown.Value.Value = 2;

            dropdown.Options.Value = new[] { "D", "E", "F" };

            Assert.AreEqual(2, dropdown.Value.Value, "失敗した ReplaceOptions の番号が残った");
        }

        [Test]
        public void DropdownCurrentIsReadableAfterDispose()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "A", "B" });
            dropdown.Value.Value = 1;

            dropdown.Dispose();

            Assert.AreEqual("B", dropdown.Current.CurrentValue);
        }

        [Test]
        public void DropdownReplaceOptionsWithSameListSelectsIndex()
        {
            var options = new[] { "A", "B" };
            var dropdown = window.AddDropdown("Mode", options);

            dropdown.ReplaceOptions(options, 1);

            Assert.AreEqual(1, dropdown.Value.Value);
        }

        [Test]
        public void SelectButtonsCurrentIsSelectedName()
        {
            var buttons = window.AddSelectButtons("Mode", new[] { "A", "B", "C" });

            buttons.Value.Value = 2;

            Assert.AreEqual("C", buttons.Current.CurrentValue);
        }

        [Test]
        public void MultiSelectButtonsCurrentListsSelectedNames()
        {
            var buttons = window.AddMultiSelectButtons("Mode", new[] { "A", "B", "C" });

            buttons.Value.Value = new[] { 0, 2 };

            CollectionAssert.AreEqual(new[] { "A", "C" }, buttons.Current.CurrentValue);
        }

        [Test]
        public void MultiToggleCurrentListsNamesThatAreOn()
        {
            var toggles = window.AddMultiToggle("Flags", new[] { "A", "B", "C" });

            toggles.Values[1].Value = true;

            CollectionAssert.AreEqual(new[] { "B" }, toggles.Current.CurrentValue);
        }

        [Test]
        public void MultiToggleValuesShrinkWhenOptionsShrink()
        {
            var names = new ReactiveProperty<IReadOnlyList<string>>(new[] { "A", "B", "C" });
            var toggles = window.AddMultiToggle("Flags", names);

            names.Value = new[] { "A" };

            Assert.AreEqual(1, toggles.Values.Count);
        }

        [Test]
        public void RadioCurrentIsSelectedName()
        {
            var radio = window.AddRadio("Mode", new[] { "A", "B" }, 1);

            Assert.AreEqual("B", radio.Current.CurrentValue);
        }

        [Test]
        public void MultiDropdownCurrentListsSelectedNames()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B", "C" });

            dropdown.Value.Value = new[] { 1 };

            CollectionAssert.AreEqual(new[] { "B" }, dropdown.Current.CurrentValue);
        }

        [Test]
        public void MultiDropdownListMovesUnderWindowWhenOpenedAndBackWhenClosed()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var list = dropdown.Root.Q("list");

            dropdown.ToggleList();
            Assert.AreSame(window.Root, list.parent, "開いた一覧が、窓の直下にない");

            dropdown.ToggleList();
            Assert.AreSame(dropdown.Root, list.parent, "閉じた一覧が、パーツへ戻っていない");
        }

        [Test]
        public void MultiDropdownOpenAddsBackdropAndCloseRemovesIt()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var searchRoot = window.Root.parent ?? window.Root;

            dropdown.ToggleList();
            var backdrop = searchRoot.Q(className: AnchoredOverlay.BackdropClass);
            Assert.IsNotNull(backdrop, "開いたのに、背景の板がない");
            Assert.AreEqual(PickingMode.Position, backdrop.pickingMode, "板が押せない");

            dropdown.ToggleList();
            Assert.IsNull(searchRoot.Q(className: AnchoredOverlay.BackdropClass), "閉じたのに、板が残っている");
        }

        [Test]
        public void MultiDropdownPlacesBackdropBeforeWindowUnderParent()
        {
            var layer = new VisualElement();
            layer.Add(window.Root);
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });

            dropdown.ToggleList();
            var backdrop = layer.Q(className: AnchoredOverlay.BackdropClass);
            Assert.IsNotNull(backdrop, "開いたのに、背景の板がない");
            Assert.AreEqual(layer.IndexOf(window.Root) - 1, layer.IndexOf(backdrop), "板が、窓の直前にない");

            dropdown.ToggleList();
            Assert.IsNull(layer.Q(className: AnchoredOverlay.BackdropClass), "閉じたのに、板が残っている");
        }

        [Test]
        public void MultiDropdownDisposeWhileOpenRemovesBackdrop()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var searchRoot = window.Root.parent ?? window.Root;
            dropdown.ToggleList();

            dropdown.Dispose();

            Assert.IsNull(searchRoot.Q(className: AnchoredOverlay.BackdropClass), "破棄したのに、板が残っている");
        }

        [Test]
        public void MultiDropdownClosesListWhenVisibleIsFalse()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var list = dropdown.Root.Q("list");
            dropdown.ToggleList();

            dropdown.Visible.Value = false;

            Assert.AreSame(dropdown.Root, list.parent, "非表示にしたのに、一覧が窓の直下に残っている");
        }

        [Test]
        public void MultiDropdownDisposeWhileOpenReturnsListToPart()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var list = dropdown.Root.Q("list");
            dropdown.ToggleList();

            dropdown.Dispose();

            Assert.AreSame(dropdown.Root, list.parent, "破棄したのに、一覧が窓の直下に残っている");
        }

        [Test]
        public void MultiDropdownClosesListWhenInteractableIsFalse()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var list = dropdown.Root.Q("list");
            dropdown.ToggleList();

            dropdown.Interactable.Value = false;

            Assert.AreSame(dropdown.Root, list.parent, "無効にしたのに、一覧が窓の直下に残っている");
        }

        [Test]
        public void MultiSelectButtonsDeselectsRemovedIndicesWhenOptionsShrink()
        {
            var names = new ReactiveProperty<IReadOnlyList<string>>(new[] { "A", "B", "C" });
            var buttons = window.AddMultiSelectButtons("Mode", names);
            buttons.Value.Value = new[] { 0, 2 };

            names.Value = new[] { "A", "B" };

            CollectionAssert.AreEqual(new[] { 0 }, buttons.Value.Value);
            CollectionAssert.AreEqual(new[] { "A" }, buttons.Current.CurrentValue);
        }

        [Test]
        public void MultiSelectButtonsKeepsSelectionWhileOptionsEmpty()
        {
            var names = new ReactiveProperty<IReadOnlyList<string>>(new string[0]);
            var buttons = window.AddMultiSelectButtons("Mode", names);
            buttons.Value.Value = new[] { 1 };

            names.Value = new[] { "A", "B", "C" };

            CollectionAssert.AreEqual(new[] { 1 }, buttons.Value.Value, "選択肢が入る前に選択が消えている");
            CollectionAssert.AreEqual(new[] { "B" }, buttons.Current.CurrentValue);
        }

        [Test]
        public void DropdownValueClampsToLastIndexWhenOptionsShrink()
        {
            var options = new ReactiveProperty<IReadOnlyList<string>>(new[] { "A", "B", "C" });
            var dropdown = window.AddDropdown("Mode", options, 2);

            options.Value = new[] { "A", "B" };

            Assert.AreEqual(1, dropdown.Value.Value);
            Assert.AreEqual("B", dropdown.Current.CurrentValue);
        }

        [Test]
        public void VisibleFalseHidesPart()
        {
            var label = window.AddLabel("text");

            label.Visible.Value = false;

            Assert.AreEqual(DisplayStyle.None, label.Root.style.display.value);
        }
    }
}
