using System;
using System.Collections.Generic;
using R3;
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
            Options.Subscribe(names =>
                {
                    Rebuild(names);
                    // 選択肢が減ったとき、なくなった番号を選択から外す
                    Value.Value = OptionNames.Within(Value.Value, names.Count);
                })
                .AddTo(Disposables);
            Value.Subscribe(_ => ShowSelection()).AddTo(Disposables);
            BindCurrent(() => OptionNames.Pick(Options.Value, Value.Value), Value.AsUnitObservable(), Options.AsUnitObservable());
            Current.Subscribe(names => header.text = names.Count > 0 ? string.Join(", ", names) : NoneText)
                .AddTo(Disposables);
            Disposable.Create(listOverlay.Close).AddTo(Disposables);

            // 開いた一覧は Root の外にあり、Visible と Interactable が掛かる対象から外れるので、閉じる
            Visible.AsObservable().CombineLatest(Interactable.AsObservable(), (isVisible, isInteractable) => isVisible && isInteractable)
                .Subscribe(isAvailable =>
                {
                    if (!isAvailable)
                    {
                        listOverlay.Close();
                    }
                })
                .AddTo(Disposables);
        }

        internal void ToggleList()
        {
            listOverlay.Toggle();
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
