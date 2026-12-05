using System.Collections.Generic;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class DropdownPart : ValuePart<int, string>
    {
        private int? replacingIndex;

        public UiValue<IReadOnlyList<string>> Options { get; }

        internal DropdownPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options, int initialIndex)
            : base("Dropdown", label, initialIndex)
        {
            var dropdown = Root.Q<DropdownField>("input");
            Options = BindProperty(options);

            Disposables.Add(Options.Subscribe(names =>
            {
                dropdown.choices = new List<string>(names);
                var selectedIndex = replacingIndex ?? Value.Value;
                // Value の購読者が Options を変えても、ReplaceOptions の番号を使わないよう、通知の前に消す
                replacingIndex = null;
                // 選択肢が減ったとき、なくなった番号を指したままにしない
                Value.Value = OptionNames.Within(selectedIndex, names.Count);
                ShowSelection(dropdown);
            }));
            Disposables.Add(Value.Subscribe(_ => ShowSelection(dropdown)));
            dropdown.RegisterValueChangedCallback(_ => Value.Value = dropdown.index);
            Disposables.Add(Value.Subscribe(_ => ShowCurrent()));
            Disposables.Add(Options.Subscribe(_ => ShowCurrent()));
        }

        public void Select(string name)
        {
            for (var i = 0; i < Options.Value.Count; i++)
            {
                if (Options.Value[i] == name)
                {
                    Value.Value = i;
                    return;
                }
            }
        }

        // Options と Value を別々に入れると、古い番号を新しい選択肢に当てた選択が、一度通知される
        public void ReplaceOptions(IReadOnlyList<string> options, int selectedIndex)
        {
            // 同じリストを渡されても通知されるよう、複製して入れる。複製の例外で番号が残らないよう、先に作る
            var copiedOptions = new List<string>(options);
            replacingIndex = selectedIndex;
            Options.Value = copiedOptions;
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
