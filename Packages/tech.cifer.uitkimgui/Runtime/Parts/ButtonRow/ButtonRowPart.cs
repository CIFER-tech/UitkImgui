using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class ButtonRowPart : CurrentPart<string>
    {
        private readonly EventListeners<Action<int>> clickedListeners = new();

        private readonly VisualElement row;

        public UiValue<IReadOnlyList<string>> Options { get; }

        public event Action<int> Clicked
        {
            add => clickedListeners.Add(value);
            remove => clickedListeners.Remove(value);
        }

        internal ButtonRowPart(Bindable<IReadOnlyList<string>> options) : base("ButtonRow", string.Empty)
        {
            row = Root.Q("row");
            Options = BindProperty(options);
            SetCurrent(string.Empty);
            Disposables.Add(Options.Subscribe(Rebuild));
            Disposables.Add(new DisposableAction(clickedListeners.Clear));
        }

        internal Task<int> WaitForClickAsync(CancellationToken cancellationToken)
        {
            var waiter = new ClickWaiter<int>();
            Action<int> onClicked = waiter.Complete;
            Clicked += onClicked;
            return waiter.Start(Disposables, () => Clicked -= onClicked, cancellationToken);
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

        internal void OnButtonClicked(int index, string name)
        {
            SetCurrent(name);
            clickedListeners.Raise(index);
        }
    }
}
