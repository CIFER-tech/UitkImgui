using System;
using System.Collections.Generic;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class MultiSelectButtonsPart : ValuePart<IReadOnlyList<int>, IReadOnlyList<string>>
    {
        private const string SelectedClass = "uitkimgui-part__row-button--selected";

        private readonly VisualElement row;

        public ReactiveProperty<IReadOnlyList<string>> Options { get; }

        internal MultiSelectButtonsPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options)
            : base("MultiSelectButtons", label, Array.Empty<int>())
        {
            row = Root.Q("row");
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
        }

        private void Rebuild(IReadOnlyList<string> names)
        {
            row.Clear();
            for (var i = 0; i < names.Count; i++)
            {
                var index = i;
                var button = new Button(() => Value.Value = OptionNames.Toggled(Value.Value, index)) { text = names[i] };
                button.AddToClassList("uitkimgui-part__row-button");
                row.Add(button);
            }
            ShowSelection();
        }

        private void ShowSelection()
        {
            for (var i = 0; i < row.childCount; i++)
            {
                row[i].EnableInClassList(SelectedClass, OptionNames.Contains(Value.Value, i));
            }
        }
    }
}
