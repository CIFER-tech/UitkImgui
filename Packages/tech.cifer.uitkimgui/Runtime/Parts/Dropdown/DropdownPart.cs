using System.Collections.Generic;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class DropdownPart : ValuePart<int, string>
    {
        public UiValue<IReadOnlyList<string>> Options { get; }

        internal DropdownPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options, int initialIndex)
            : base("Dropdown", label, initialIndex)
        {
            var dropdown = Root.Q<DropdownField>("input");
            Options = BindProperty(options);

            Options.Subscribe(names =>
                {
                    dropdown.choices = new List<string>(names);
                    // 選択肢が減ったとき、なくなった番号を指したままにしない
                    Value.Value = OptionNames.Within(Value.Value, names.Count);
                    ShowSelection(dropdown);
                })
                .AddTo(Disposables);
            Value.Subscribe(_ => ShowSelection(dropdown)).AddTo(Disposables);
            dropdown.RegisterValueChangedCallback(_ => Value.Value = dropdown.index);
            BindCurrent(Value.AsObservable().CombineLatest(Options.AsObservable(), (index, names) => OptionNames.At(names, index)));
        }

        private void ShowSelection(DropdownField dropdown)
        {
            dropdown.SetValueWithoutNotify(OptionNames.At(Options.Value, Value.Value));
        }
    }
}
