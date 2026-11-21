using System.Collections.Generic;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class RadioPart : ValuePart<int, string>
    {
        private const string SelectedClass = "uitkimgui-radio__item--selected";
        private const string HorizontalClass = "uitkimgui-radio--horizontal";

        private readonly VisualElement items;

        public ReactiveProperty<IReadOnlyList<string>> Options { get; }

        internal RadioPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options, int initialIndex, bool isHorizontal)
            : base("Radio", label, initialIndex)
        {
            items = Root.Q("items");
            items.EnableInClassList(HorizontalClass, isHorizontal);
            Options = BindProperty(options);
            Options.Subscribe(names =>
                {
                    Rebuild(names);
                    // 選択肢が減ったとき、なくなった番号を指したままにしない
                    Value.Value = OptionNames.Within(Value.Value, names.Count);
                })
                .AddTo(Disposables);
            Value.Subscribe(_ => ShowSelection()).AddTo(Disposables);
            BindCurrent(Value.CombineLatest(Options, (index, names) => OptionNames.At(names, index)));
        }

        private void Rebuild(IReadOnlyList<string> names)
        {
            items.Clear();
            for (var i = 0; i < names.Count; i++)
            {
                var index = i;
                var item = new VisualElement();
                item.AddToClassList("uitkimgui-radio__item");
                var mark = new VisualElement();
                mark.AddToClassList("uitkimgui-radio__mark");
                item.Add(mark);
                item.Add(new Label(names[i]));
                item.RegisterCallback<ClickEvent>(_ => Value.Value = index);
                items.Add(item);
            }
            ShowSelection();
        }

        private void ShowSelection()
        {
            for (var i = 0; i < items.childCount; i++)
            {
                items[i].EnableInClassList(SelectedClass, i == Value.Value);
            }
        }
    }
}
