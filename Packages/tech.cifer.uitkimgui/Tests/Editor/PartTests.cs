using System.Collections.Generic;
using NUnit.Framework;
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
            var text = new UiValue<string>("before");
            var label = window.AddLabel(text);

            text.Value = "after";

            Assert.AreEqual("after", label.Current.Value);
            Assert.AreEqual("after", label.Root.Q<Label>("label").text);
        }

        [Test]
        public void ToggleCurrentIsOnOrOff()
        {
            var toggle = window.AddToggle("Flag");

            Assert.AreEqual("OFF", toggle.Current.Value);
            toggle.Value.Value = true;
            Assert.AreEqual("ON", toggle.Current.Value);
        }

        [Test]
        public void SliderValueWriteUpdatesUiAndCurrent()
        {
            var slider = window.AddSlider("Value", 0f, 100f, 50f);

            slider.Value.Value = 25f;

            Assert.AreEqual(25f, slider.Root.Q<Slider>("input").value, "Value が UI に反映されない");
            Assert.AreEqual("25", slider.Current.Value);
        }

        [Test]
        public void SliderValueWrittenOutsideRangeIsClamped()
        {
            var slider = window.AddSlider("Value", 0f, 10f, 5f);

            slider.Value.Value = 100f;

            Assert.AreEqual(10f, slider.Value.Value);
            Assert.AreEqual("10", slider.Current.Value);
        }

        [Test]
        public void SliderMaxCanChangeLater()
        {
            var max = new UiValue<float>(10f);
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

            Assert.AreEqual("OptionB", dropdown.Current.Value);
        }

        [Test]
        public void DropdownOptionChangeUpdatesCurrent()
        {
            var options = new UiValue<IReadOnlyList<string>>(new[] { "A", "B" });
            var dropdown = window.AddDropdown("Mode", options, 1);

            options.Value = new[] { "A", "Renamed" };

            Assert.AreEqual("Renamed", dropdown.Current.Value);
        }

        [Test]
        public void DropdownSelectByName()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "A", "B" });

            dropdown.Select("B");

            Assert.AreEqual(1, dropdown.Value.Value, "名前の番号が選ばれない");
            Assert.AreEqual("B", dropdown.Current.Value, "Current が選んだ名前にならない");
        }

        [Test]
        public void DropdownSelectUnknownNameKeepsSelection()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "A", "B" }, 1);

            dropdown.Select("Z");

            Assert.AreEqual(1, dropdown.Value.Value, "ない名前で、選択が変わった");
        }

        [Test]
        public void DropdownReplaceOptionsNotifiesOnlyFinalSelection()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "A", "B" }, 1);
            var values = new List<int>();
            var names = new List<string>();
            dropdown.Value.Changed += values.Add;
            dropdown.Current.Changed += names.Add;

            dropdown.ReplaceOptions(new[] { "C", "D", "E" }, 2);

            CollectionAssert.AreEqual(new[] { 2 }, values, "途中の番号が通知された");
            CollectionAssert.AreEqual(new[] { "E" }, names, "途中の名前が通知された");
        }

        [Test]
        public void DropdownOptionChangeInsideReplaceNotificationKeepsSelection()
        {
            var dropdown = window.AddDropdown("Mode", new[] { "A", "B" });
            dropdown.Value.Changed += index =>
            {
                if (index == 2)
                {
                    dropdown.Value.Value = 0;
                    dropdown.Options.Value = new[] { "F", "G", "H" };
                }
            };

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

            Assert.AreEqual("B", dropdown.Current.Value, "破棄したあとに、最後の名前が読めない");
        }

        [Test]
        public void DropdownReplaceOptionsWithSameListSelectsIndex()
        {
            var options = new[] { "A", "B" };
            var dropdown = window.AddDropdown("Mode", options);

            dropdown.ReplaceOptions(options, 1);

            Assert.AreEqual(1, dropdown.Value.Value, "同じリストを渡すと、番号が反映されない");
        }

        [Test]
        public void RecordButtonShowsRecordIconWhenIdle()
        {
            var part = window.AddRecordButton();

            var icon = part.Root.Q<ShapeIcon>();

            Assert.AreEqual(ShapeIconKind.Record, icon.Kind, "停止中のアイコンが丸でない");
            Assert.IsTrue(icon.ClassListContains("uitkimgui-record__icon--idle"), "停止中の丸が赤くならない");
        }

        [Test]
        public void RecordButtonShowsStopIconWhenRecording()
        {
            var part = window.AddRecordButton();

            part.IsRecording.Value = true;

            var icon = part.Root.Q<ShapeIcon>();
            Assert.AreEqual(ShapeIconKind.Stop, icon.Kind, "録画中のアイコンが四角でない");
            Assert.IsFalse(icon.ClassListContains("uitkimgui-record__icon--idle"), "録画中の四角が赤いまま");
        }

        [Test]
        public void RecordButtonReturnsToRecordIcon()
        {
            var part = window.AddRecordButton();
            part.IsRecording.Value = true;

            part.IsRecording.Value = false;

            Assert.AreEqual(ShapeIconKind.Record, part.Root.Q<ShapeIcon>().Kind, "停止に戻しても、丸に戻らない");
        }

        [Test]
        public void SelectButtonsCurrentIsSelectedName()
        {
            var buttons = window.AddSelectButtons("Mode", new[] { "A", "B", "C" });

            buttons.Value.Value = 2;

            Assert.AreEqual("C", buttons.Current.Value);
        }

        [Test]
        public void MultiSelectButtonsCurrentListsSelectedNames()
        {
            var buttons = window.AddMultiSelectButtons("Mode", new[] { "A", "B", "C" });

            buttons.Value.Value = new[] { 0, 2 };

            CollectionAssert.AreEqual(new[] { "A", "C" }, buttons.Current.Value);
        }

        [Test]
        public void MultiToggleCurrentListsNamesThatAreOn()
        {
            var toggles = window.AddMultiToggle("Flags", new[] { "A", "B", "C" });

            toggles.Values[1].Value = true;

            CollectionAssert.AreEqual(new[] { "B" }, toggles.Current.Value);
        }

        [Test]
        public void MultiToggleCurrentIsUpToDateInValueSubscriberAfterOptionsChange()
        {
            var toggles = window.AddMultiToggle("Flags", new[] { "A", "B" });
            IReadOnlyList<string> namesInSubscriber = null;
            toggles.Values[0].Changed += _ => namesInSubscriber = toggles.Current.Value;
            toggles.Options.Value = new[] { "C", "D" };

            toggles.Values[0].Value = true;

            CollectionAssert.AreEqual(new[] { "C" }, namesInSubscriber, "利用側の購読の中で、Current が古い");
        }

        [Test]
        public void MultiToggleValuesShrinkWhenOptionsShrink()
        {
            var names = new UiValue<IReadOnlyList<string>>(new[] { "A", "B", "C" });
            var toggles = window.AddMultiToggle("Flags", names);

            names.Value = new[] { "A" };

            Assert.AreEqual(1, toggles.Values.Count);
        }

        [Test]
        public void RadioCurrentIsSelectedName()
        {
            var radio = window.AddRadio("Mode", new[] { "A", "B" }, 1);

            Assert.AreEqual("B", radio.Current.Value);
        }

        [Test]
        public void MultiDropdownCurrentListsSelectedNames()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B", "C" });

            dropdown.Value.Value = new[] { 1 };

            CollectionAssert.AreEqual(new[] { "B" }, dropdown.Current.Value);
        }

        [Test]
        public void MultiDropdownEmptyOptionsShowNoNames()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            dropdown.Select("A", "B");

            dropdown.Options.Value = new string[0];

            CollectionAssert.IsEmpty(dropdown.Current.Value, "選択肢がないのに、名前が並ぶ");
            Assert.AreEqual("-", dropdown.Root.Q<Button>("header").text, "選択肢がないときの見出しが違う");
            CollectionAssert.AreEqual(new[] { 0, 1 }, dropdown.Value.Value, "選択が消えた");

            dropdown.Options.Value = new[] { "C", "D" };

            CollectionAssert.AreEqual(new[] { "C", "D" }, dropdown.Current.Value, "選択肢を戻しても、名前が戻らない");
        }

        [Test]
        public void MultiSelectButtonsCurrentSkipsIndexOutOfOptions()
        {
            var buttons = window.AddMultiSelectButtons("Mode", new[] { "A", "B" });

            buttons.Value.Value = new[] { 0, 5 };

            CollectionAssert.AreEqual(new[] { "A" }, buttons.Current.Value);
        }

        [Test]
        public void MultiDropdownCurrentNotifiesWhenOnlyIndexChanges()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "A" });
            dropdown.Value.Value = new[] { 0 };
            var changeCount = 0;
            dropdown.Current.Changed += _ => changeCount++;

            dropdown.Value.Value = new[] { 1 };

            Assert.AreEqual(1, changeCount, "同じ名前の別の番号を選んでも、通知されない");
        }

        [Test]
        public void MultiSelectButtonsSameOptionsDoNotNotifyCurrent()
        {
            var buttons = window.AddMultiSelectButtons("Mode", new[] { "A", "B" });
            buttons.Value.Value = new[] { 0 };
            var changeCount = 0;
            buttons.Current.Changed += _ => changeCount++;

            buttons.Options.Value = new[] { "A", "B" };

            Assert.AreEqual(0, changeCount, "番号も名前も同じなのに、通知された");
        }

        [Test]
        public void MultiToggleSameOptionsDoNotNotifyCurrent()
        {
            var toggles = window.AddMultiToggle("Flags", new[] { "A", "B" });
            toggles.Values[0].Value = true;
            var changeCount = 0;
            toggles.Current.Changed += _ => changeCount++;

            toggles.Options.Value = new[] { "A", "B" };

            Assert.AreEqual(0, changeCount, "番号も名前も同じなのに、通知された");
        }

        [Test]
        public void MultiDropdownRemovesDuplicateIndices()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var values = new List<IReadOnlyList<int>>();
            dropdown.Value.Changed += values.Add;

            dropdown.Value.Value = new[] { 0, 0 };

            Assert.AreEqual(1, values.Count, "重複した値が通知された");
            CollectionAssert.AreEqual(new[] { 0 }, values[0], "重複が除かれない");
            CollectionAssert.AreEqual(new[] { "A" }, dropdown.Current.Value);
        }

        [Test]
        public void MultiSelectButtonsRemovesDuplicateIndices()
        {
            var buttons = window.AddMultiSelectButtons("Mode", new[] { "A", "B" });
            var values = new List<IReadOnlyList<int>>();
            buttons.Value.Changed += values.Add;

            buttons.Value.Value = new[] { 1, 0, 1 };

            Assert.AreEqual(1, values.Count, "重複した値が通知された");
            CollectionAssert.AreEqual(new[] { 1, 0 }, values[0], "重複が除かれないか、順が変わった");
            CollectionAssert.AreEqual(new[] { "B", "A" }, buttons.Current.Value);
        }

        [Test]
        public void MultiSelectButtonsWritingDuplicatesBackInSubscriberStops()
        {
            var buttons = window.AddMultiSelectButtons("Mode", new[] { "A", "B" });
            var lockedIndices = new[] { 0, 0 };
            var changeCount = 0;
            buttons.Value.Changed += _ =>
            {
                changeCount++;
                // 直っていないときに、スタックオーバーフローで Editor ごと落ちないようにする
                if (changeCount < 10)
                {
                    buttons.Value.Value = lockedIndices;
                }
            };

            buttons.Value.Value = new[] { 1 };

            Assert.AreEqual(2, changeCount, "書き戻しの通知が繰り返す");
            CollectionAssert.AreEqual(new[] { 0 }, buttons.Value.Value);
        }

        [Test]
        public void MultiDropdownSelectReplacesSelection()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B", "C" });
            dropdown.Select("B");

            dropdown.Select("C", "A");

            CollectionAssert.AreEqual(new[] { 0, 2 }, dropdown.Value.Value, "選択が、指定した名前だけにならない");
            CollectionAssert.AreEqual(new[] { "A", "C" }, dropdown.Current.Value, "名前が選択肢の順にならない");
        }

        [Test]
        public void MultiDropdownSelectAcceptsList()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });

            dropdown.Select(new List<string> { "B" });

            CollectionAssert.AreEqual(new[] { 1 }, dropdown.Value.Value, "List で渡した名前が選ばれない");
        }

        [Test]
        public void MultiDropdownSelectIgnoresUnknownNames()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });

            dropdown.Select("B", "Z");

            CollectionAssert.AreEqual(new[] { 1 }, dropdown.Value.Value, "選択肢にない名前があると、ある名前が選ばれない");
        }

        [Test]
        public void MultiDropdownSelectWithoutNamesClearsSelectionOutsideOptions()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            dropdown.Select("B");
            dropdown.Options.Value = new string[0];

            dropdown.Select();

            CollectionAssert.IsEmpty(dropdown.Value.Value, "選択肢が空のあいだに残る番号が、外れない");
        }

        [Test]
        public void MultiDropdownSelectSameSelectionDoesNotNotify()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            dropdown.Select("A", "B");
            var changeCount = 0;
            dropdown.Value.Changed += _ => changeCount++;

            dropdown.Select("B", "A");

            Assert.AreEqual(0, changeCount, "同じ選択が通知された");
        }

        [Test]
        public void MultiDropdownReplaceOptionsNotifiesOnlyFinalSelection()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            dropdown.Select("A", "B");
            var values = new List<IReadOnlyList<int>>();
            var names = new List<IReadOnlyList<string>>();
            dropdown.Value.Changed += values.Add;
            dropdown.Current.Changed += names.Add;

            dropdown.ReplaceOptions(new[] { "C", "D", "E" }, new[] { 2 });

            Assert.AreEqual(1, values.Count, "途中の選択が通知された");
            CollectionAssert.AreEqual(new[] { 2 }, values[0], "指定した番号が通知されない");
            Assert.AreEqual(1, names.Count, "途中の名前か、同じ名前が通知された");
            CollectionAssert.AreEqual(new[] { "E" }, names[0], "選んだ名前が通知されない");
        }

        [Test]
        public void MultiDropdownReplaceOptionsWithSameSelectionDoesNotNotify()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            dropdown.Select("B");
            var changeCount = 0;
            dropdown.Value.Changed += _ => changeCount++;

            dropdown.ReplaceOptions(new[] { "C", "D" }, new[] { 1 });

            Assert.AreEqual(0, changeCount, "同じ選択が通知された");
        }

        [Test]
        public void MultiDropdownReplaceOptionsWithOutOfRangeIndexDoesNotNotifySameSelection()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            dropdown.Select("B");
            var changeCount = 0;
            dropdown.Value.Changed += _ => changeCount++;

            dropdown.ReplaceOptions(new[] { "C", "D" }, new[] { 1, 5 });

            Assert.AreEqual(0, changeCount, "範囲の外の番号があると、同じ選択が通知される");
        }

        [Test]
        public void MultiDropdownReplaceOptionsWithSameListSelectsIndices()
        {
            var options = new[] { "A", "B" };
            var dropdown = window.AddMultiDropdown("Mode", options);

            dropdown.ReplaceOptions(options, new[] { 1, 5 });

            CollectionAssert.AreEqual(new[] { 1 }, dropdown.Value.Value, "指定した番号が反映されないか、範囲の外の番号が残る");
        }

        [Test]
        public void MultiDropdownReplaceOptionsSortsAndRemovesDuplicateIndices()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });

            dropdown.ReplaceOptions(new[] { "C", "D" }, new[] { 1, 0, 1 });

            CollectionAssert.AreEqual(new[] { 0, 1 }, dropdown.Value.Value, "番号の重複か、順序の乱れが残る");
        }

        [Test]
        public void MultiDropdownOptionChangeInsideReplaceNotificationKeepsSelection()
        {
            var dropdown = window.AddMultiDropdown("Mode", new[] { "A", "B" });
            var isHandled = false;
            dropdown.Value.Changed += _ =>
            {
                if (!isHandled)
                {
                    isHandled = true;
                    dropdown.Value.Value = new[] { 0 };
                    dropdown.Options.Value = new[] { "F", "G", "H" };
                }
            };

            dropdown.ReplaceOptions(new[] { "C", "D", "E" }, new[] { 2 });

            CollectionAssert.AreEqual(new[] { 0 }, dropdown.Value.Value, "購読者の選択が、ReplaceOptions の番号で上書きされた");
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

            dropdown.IsVisible.Value = false;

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

            dropdown.IsInteractable.Value = false;

            Assert.AreSame(dropdown.Root, list.parent, "無効にしたのに、一覧が窓の直下に残っている");
        }

        [Test]
        public void MultiSelectButtonsDeselectsRemovedIndicesWhenOptionsShrink()
        {
            var names = new UiValue<IReadOnlyList<string>>(new[] { "A", "B", "C" });
            var buttons = window.AddMultiSelectButtons("Mode", names);
            buttons.Value.Value = new[] { 0, 2 };

            names.Value = new[] { "A", "B" };

            CollectionAssert.AreEqual(new[] { 0 }, buttons.Value.Value);
            CollectionAssert.AreEqual(new[] { "A" }, buttons.Current.Value);
        }

        [Test]
        public void MultiSelectButtonsKeepsSelectionWhileOptionsEmpty()
        {
            var names = new UiValue<IReadOnlyList<string>>(new string[0]);
            var buttons = window.AddMultiSelectButtons("Mode", names);
            buttons.Value.Value = new[] { 1 };

            names.Value = new[] { "A", "B", "C" };

            CollectionAssert.AreEqual(new[] { 1 }, buttons.Value.Value, "選択肢が入る前に選択が消えている");
            CollectionAssert.AreEqual(new[] { "B" }, buttons.Current.Value);
        }

        [Test]
        public void DropdownValueClampsToLastIndexWhenOptionsShrink()
        {
            var options = new UiValue<IReadOnlyList<string>>(new[] { "A", "B", "C" });
            var dropdown = window.AddDropdown("Mode", options, 2);

            options.Value = new[] { "A", "B" };

            Assert.AreEqual(1, dropdown.Value.Value);
            Assert.AreEqual("B", dropdown.Current.Value);
        }

        [Test]
        public void VisibleFalseHidesPart()
        {
            var label = window.AddLabel("text");

            label.IsVisible.Value = false;

            Assert.AreEqual(DisplayStyle.None, label.Root.style.display.value);
        }
    }
}
