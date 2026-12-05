using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class ButtonPart : CurrentPart<string>
    {
        private readonly EventListeners<Action> clickedListeners = new();

        public event Action Clicked
        {
            add => clickedListeners.Add(value);
            remove => clickedListeners.Remove(value);
        }

        internal ButtonPart(Bindable<string> label) : base("Button", label)
        {
            BindCurrent(Label);
            Root.Q<Button>("label").clicked += Click;
            Disposables.Add(new DisposableAction(clickedListeners.Clear));
        }

        internal void Click()
        {
            clickedListeners.Raise();
        }

        internal Task<bool> WaitForClickAsync(CancellationToken cancellationToken)
        {
            var waiter = new ClickWaiter<bool>();
            Action onClicked = () => waiter.Complete(true);
            Clicked += onClicked;
            return waiter.Start(Disposables, () => Clicked -= onClicked, cancellationToken);
        }
    }
}
