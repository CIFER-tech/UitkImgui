using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class StartStopButtonPart : UIPart
    {
        private const string RecordIconClass = "uitkimgui-start-stop__icon--record";

        private readonly EventListeners<Action> clickedListeners = new();

        // 開始や停止は失敗することがあるので、押しても部品は変えず、利用側が結果を入れる
        public UiValue<bool> IsActive { get; } = new(false);

        public event Action Clicked
        {
            add => clickedListeners.Add(value);
            remove => clickedListeners.Remove(value);
        }

        internal StartStopButtonPart() : base("StartStopButton", string.Empty)
        {
            var button = Root.Q<Button>("button");
            var icon = new ShapeIcon(ShapeIconKind.Record);
            button.Add(icon);
            button.clicked += Click;

            Disposables.Add(IsActive);
            Disposables.Add(IsActive.Subscribe(isActive =>
            {
                icon.Kind = isActive ? ShapeIconKind.Stop : ShapeIconKind.Record;
                icon.EnableInClassList(RecordIconClass, !isActive);
            }));
            Disposables.Add(new DisposableAction(clickedListeners.Clear));
        }

        internal void Click()
        {
            clickedListeners.Raise();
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
