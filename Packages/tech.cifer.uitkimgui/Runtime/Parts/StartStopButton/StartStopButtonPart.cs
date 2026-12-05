using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class StartStopButtonPart : CurrentPart<string>
    {
        private readonly EventListeners<Action> clickedListeners = new();
        private readonly Button button;
        private readonly Label status;

        // 開始や停止は失敗することがあるので、押しても部品は変えず、利用側が結果を入れる
        public UiValue<bool> IsActive { get; } = new(false);
        public UiValue<string> StartText { get; } = new("Record");
        public UiValue<string> StopText { get; } = new("Stop");
        public UiValue<string> InactiveStatusText { get; } = new("Stopped");
        public UiValue<string> ActiveStatusText { get; } = new("Recording");
        public UiValue<Color> ActiveStatusColor { get; } = new(Color.red);

        public event Action Clicked
        {
            add => clickedListeners.Add(value);
            remove => clickedListeners.Remove(value);
        }

        internal StartStopButtonPart() : base("StartStopButton", string.Empty)
        {
            button = Root.Q<Button>("button");
            status = Root.Q<Label>("status");
            button.clicked += Click;

            Disposables.Add(IsActive);
            Disposables.Add(StartText);
            Disposables.Add(StopText);
            Disposables.Add(InactiveStatusText);
            Disposables.Add(ActiveStatusText);
            Disposables.Add(ActiveStatusColor);
            Disposables.Add(IsActive.Subscribe(_ => ShowState()));
            Disposables.Add(StartText.Subscribe(_ => ShowState()));
            Disposables.Add(StopText.Subscribe(_ => ShowState()));
            Disposables.Add(InactiveStatusText.Subscribe(_ => ShowState()));
            Disposables.Add(ActiveStatusText.Subscribe(_ => ShowState()));
            Disposables.Add(ActiveStatusColor.Subscribe(_ => ShowState()));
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

        private void ShowState()
        {
            var isActive = IsActive.Value;
            button.text = isActive ? StopText.Value : StartText.Value;
            status.text = isActive ? ActiveStatusText.Value : InactiveStatusText.Value;
            status.style.color = isActive ? new StyleColor(ActiveStatusColor.Value) : new StyleColor(StyleKeyword.Null);
            SetCurrent(status.text);
        }
    }
}
