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
        private bool isListOpen;

        public ReactiveProperty<IReadOnlyList<string>> Options { get; }

        internal MultiDropdownPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options)
            : base("MultiDropdown", label, Array.Empty<int>())
        {
            list = Root.Q("list");
            list.style.display = DisplayStyle.None;
            var header = Root.Q<Button>("header");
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
            BindCurrent(Value.CombineLatest(Options, (indices, names) => OptionNames.Pick(names, indices)));
            Current.Subscribe(names => header.text = names.Count > 0 ? string.Join(", ", names) : NoneText)
                .AddTo(Disposables);
        }

        // 選択肢の一覧は、ScrollView に切られないよう、ウィンドウ内にそのまま広げる
        private void ToggleList()
        {
            isListOpen = !isListOpen;
            list.style.display = isListOpen ? DisplayStyle.Flex : DisplayStyle.None;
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
