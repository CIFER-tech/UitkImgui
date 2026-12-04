using System.Collections.Generic;
using R3;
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
            Options.Subscribe(names =>
                {
                    Rebuild(names);
                    // 選択肢が減ったとき、なくなった番号を指したままにしない
                    Value.Value = OptionNames.Within(Value.Value, names.Count);
                })
                .AddTo(Disposables);
            Value.Subscribe(_ => ShowSelection()).AddTo(Disposables);
            BindCurrent(Value.AsObservable().CombineLatest(Options.AsObservable(), (index, names) => OptionNames.At(names, index)));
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
