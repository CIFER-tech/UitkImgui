using System.Collections.Generic;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class SelectButtonsPart : ValuePart<int, string>
    {
        private const string SelectedClass = "uitkimgui-part__row-button--selected";

        private readonly VisualElement row;

        public UiValue<IReadOnlyList<string>> Options { get; }

        internal SelectButtonsPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options, int initialIndex)
            : base("SelectButtons", label, initialIndex)
        {
            row = Root.Q("row");
            Options = BindProperty(options);
            Disposables.Add(Options.Subscribe(names =>
            {
                Rebuild(names);
                // 選択肢が減ったとき、なくなった番号を指したままにしない
                Value.Value = OptionNames.Within(Value.Value, names.Count);
            }));
            Disposables.Add(Value.Subscribe(_ => ShowSelection()));
            Disposables.Add(Value.Subscribe(_ => ShowCurrent()));
            Disposables.Add(Options.Subscribe(_ => ShowCurrent()));
        }

        private void ShowCurrent()
        {
            SetCurrent(OptionNames.At(Options.Value, Value.Value));
        }

        private void Rebuild(IReadOnlyList<string> names)
        {
            row.Clear();
            for (var i = 0; i < names.Count; i++)
            {
                var index = i;
                var button = new Button(() => Value.Value = index) { text = names[i] };
                button.AddToClassList("uitkimgui-part__row-button");
                row.Add(button);
            }
            ShowSelection();
        }

        private void ShowSelection()
        {
            for (var i = 0; i < row.childCount; i++)
            {
                row[i].EnableInClassList(SelectedClass, i == Value.Value);
            }
        }
    }
}
