using System.Collections.Generic;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class ButtonRowPart : CurrentPart<string>
    {
        private readonly Subject<int> clickSubject = new();
        private readonly VisualElement row;

        public ReactiveProperty<IReadOnlyList<string>> Options { get; }
        public Observable<int> OnClick => clickSubject;

        internal ButtonRowPart(Bindable<IReadOnlyList<string>> options) : base("ButtonRow", string.Empty)
        {
            Disposables.Add(clickSubject);
            row = Root.Q("row");
            Options = BindProperty(options);
            SetCurrent(string.Empty);
            Options.Subscribe(Rebuild).AddTo(Disposables);
        }

        private void Rebuild(IReadOnlyList<string> names)
        {
            row.Clear();
            for (var i = 0; i < names.Count; i++)
            {
                var index = i;
                var name = names[i];
                var button = new Button(() => OnButtonClicked(index, name)) { text = name };
                button.AddToClassList("uitkimgui-part__row-button");
                row.Add(button);
            }
        }

        private void OnButtonClicked(int index, string name)
        {
            SetCurrent(name);
            clickSubject.OnNext(index);
        }
    }
}
