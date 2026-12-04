using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class StartStopButtonPart : CurrentPart<string>
    {
        private readonly Subject<Unit> clickSubject = new();

        // 開始や停止は失敗することがあるので、押しても部品は変えず、利用側が結果を入れる
        public ReactiveProperty<bool> IsActive { get; } = new(false);
        public ReactiveProperty<string> StartText { get; } = new("Record");
        public ReactiveProperty<string> StopText { get; } = new("Stop");
        public ReactiveProperty<string> InactiveStatusText { get; } = new("Stopped");
        public ReactiveProperty<string> ActiveStatusText { get; } = new("Recording");
        public ReactiveProperty<Color> ActiveStatusColor { get; } = new(Color.red);
        public Observable<Unit> OnClick => clickSubject;

        internal StartStopButtonPart() : base("StartStopButton", string.Empty)
        {
            Disposables.Add(clickSubject);
            Disposables.Add(IsActive);
            Disposables.Add(StartText);
            Disposables.Add(StopText);
            Disposables.Add(InactiveStatusText);
            Disposables.Add(ActiveStatusText);
            Disposables.Add(ActiveStatusColor);

            var button = Root.Q<Button>("button");
            button.clicked += () => clickSubject.OnNext(Unit.Default);

            IsActive.CombineLatest(StartText, StopText, (isActive, startText, stopText) => isActive ? stopText : startText)
                .Subscribe(text => button.text = text)
                .AddTo(Disposables);
            BindCurrent(IsActive.CombineLatest(
                InactiveStatusText, ActiveStatusText, (isActive, inactiveText, activeText) => isActive ? activeText : inactiveText));

            var status = Root.Q<Label>("status");
            Current.Subscribe(text => status.text = text).AddTo(Disposables);
            IsActive.CombineLatest(ActiveStatusColor, (isActive, activeColor) => isActive ? new StyleColor(activeColor) : new StyleColor(StyleKeyword.Null))
                .Subscribe(color => status.style.color = color)
                .AddTo(Disposables);
        }
    }
}
