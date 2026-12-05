using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class RecordButtonPart : UIPart
    {
        internal const string IdleIconClass = "uitkimgui-record__icon--idle";

        private readonly EventListeners<Action> clickedListeners = new();

        // 開始や停止は失敗することがあるので、押しても部品は変えず、利用側が結果を入れる
        public UiValue<bool> IsRecording { get; } = new(false);

        public event Action Clicked
        {
            add => clickedListeners.Add(value);
            remove => clickedListeners.Remove(value);
        }

        internal RecordButtonPart() : base("RecordButton", string.Empty)
        {
            var button = Root.Q<Button>("button");
            var icon = new ShapeIcon(ShapeIconKind.Record);
            button.Add(icon);
            button.clicked += Click;

            Disposables.Add(IsRecording);
            Disposables.Add(IsRecording.Subscribe(isRecording =>
            {
                icon.Kind = isRecording ? ShapeIconKind.Stop : ShapeIconKind.Record;
                icon.EnableInClassList(IdleIconClass, !isRecording);
            }));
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
