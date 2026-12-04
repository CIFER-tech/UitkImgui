using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class ButtonPart : CurrentPart<string>
    {
        public event Action Clicked;

        internal ButtonPart(Bindable<string> label) : base("Button", label)
        {
            BindCurrent(Label);
            Root.Q<Button>("label").clicked += Click;
            Disposables.Add(new DisposableAction(() => Clicked = null));
        }

        internal void Click()
        {
            Clicked?.Invoke();
        }

        internal Awaitable<bool> WaitForClickAsync(CancellationToken cancellationToken)
        {
            var waiter = new ClickWaiter<bool>();
            Action onClicked = () => waiter.Complete(true);
            Clicked += onClicked;
            return waiter.Start(Disposables, () => Clicked -= onClicked, cancellationToken);
        }
    }
}
