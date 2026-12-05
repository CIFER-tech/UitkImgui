using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class MultiDropdownPart : ValuePart<IReadOnlyList<int>, IReadOnlyList<string>>
    {
        private const string NoneText = "-";

        private readonly VisualElement list;
        private readonly Button header;
        private readonly AnchoredOverlay listOverlay;

        public UiValue<IReadOnlyList<string>> Options { get; }

        internal MultiDropdownPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options)
            : base("MultiDropdown", label, Array.Empty<int>())
        {
            list = Root.Q("list");
            header = Root.Q<Button>("header");
            listOverlay = new AnchoredOverlay(list, header, Root);
            header.clicked += ToggleList;

            Options = BindProperty(options);
            Disposables.Add(Options.Subscribe(names =>
            {
                Rebuild(names);
                // 選択肢が減ったとき、なくなった番号を選択から外す
                Value.Value = OptionNames.Within(Value.Value, names.Count);
            }));
            Disposables.Add(Value.Subscribe(_ => ShowSelection()));
            BindCurrent(() => OptionNames.Pick(Options.Value, Value.Value));
            RefreshCurrentOn(Value);
            RefreshCurrentOn(Options);
            Disposables.Add(Current.Subscribe(names => header.text = names.Count > 0 ? string.Join(", ", names) : NoneText));
            Disposables.Add(new DisposableAction(listOverlay.Close));

            // 開いた一覧は Root の外にあり、IsVisible と IsInteractable が掛かる対象から外れるので、閉じる
            Disposables.Add(IsVisible.Subscribe(_ => CloseListIfUnavailable()));
            Disposables.Add(IsInteractable.Subscribe(_ => CloseListIfUnavailable()));
        }

        internal void ToggleList()
        {
            listOverlay.Toggle();
        }

        private void CloseListIfUnavailable()
        {
            if (!IsVisible.Value || !IsInteractable.Value)
            {
                listOverlay.Close();
            }
        }

        private void Rebuild(IReadOnlyList<string> names)
        {
            list.Clear();
            for (var i = 0; i < names.Count; i++)
            {
                var index = i;
                var toggle = new Toggle(names[i]);
                toggle.RegisterValueChangedCallback(changeEvent =>
                {
                    var isSelected = OptionNames.Contains(Value.Value, index);
                    if (isSelected != changeEvent.newValue)
                    {
                        Value.Value = OptionNames.Toggled(Value.Value, index);
                    }
                });
                list.Add(toggle);
            }
            ShowSelection();
        }

        private void ShowSelection()
        {
            for (var i = 0; i < list.childCount; i++)
            {
                ((Toggle)list[i]).SetValueWithoutNotify(OptionNames.Contains(Value.Value, i));
            }
        }
    }
}
