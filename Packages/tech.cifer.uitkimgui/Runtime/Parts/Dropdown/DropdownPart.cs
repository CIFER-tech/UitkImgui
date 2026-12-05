using System.Collections.Generic;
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

            Disposables.Add(Options.Subscribe(names =>
            {
                dropdown.choices = new List<string>(names);
                // 選択肢が減ったとき、なくなった番号を指したままにしない
                Value.Value = OptionNames.Within(Value.Value, names.Count);
                ShowSelection(dropdown);
            }));
            Disposables.Add(Value.Subscribe(_ => ShowSelection(dropdown)));
            dropdown.RegisterValueChangedCallback(_ => Value.Value = dropdown.index);
            Disposables.Add(Value.Subscribe(_ => ShowCurrent()));
            Disposables.Add(Options.Subscribe(_ => ShowCurrent()));
        }

        private void ShowCurrent()
        {
            SetCurrent(OptionNames.At(Options.Value, Value.Value));
        }

        private void ShowSelection(DropdownField dropdown)
        {
            dropdown.SetValueWithoutNotify(OptionNames.At(Options.Value, Value.Value));
        }
    }
}
