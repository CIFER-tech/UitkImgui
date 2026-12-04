using System.Collections.Generic;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class RadioPart : ValuePart<int, string>
    {
        private const string SelectedClass = "uitkimgui-radio__item--selected";

        private readonly VisualElement items;

        public UiValue<IReadOnlyList<string>> Options { get; }

        internal RadioPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options, int initialIndex)
            : base("Radio", label, initialIndex)
        {
            items = Root.Q("items");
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
