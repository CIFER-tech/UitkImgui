using R3;

namespace UitkImgui.R3
{
    public static class PartObservableExtensions
    {
        public static Observable<Unit> OnClickAsObservable(this ButtonPart button)
        {
            return Observable.FromEvent(handler => button.Clicked += handler, handler => button.Clicked -= handler);
        }

        public static Observable<Unit> OnClickAsObservable(this RecordButtonPart button)
        {
            return Observable.FromEvent(handler => button.Clicked += handler, handler => button.Clicked -= handler);
        }

        public static Observable<int> OnClickAsObservable(this ButtonRowPart buttonRow)
        {
            return Observable.FromEvent<int>(handler => buttonRow.Clicked += handler, handler => buttonRow.Clicked -= handler);
        }

        public static Observable<Unit> OnRecordClickAsObservable(this TransportPart transport)
        {
            return Observable.FromEvent(handler => transport.RecordClicked += handler, handler => transport.RecordClicked -= handler);
        }

        public static Observable<float> OnSeekAsObservable(this TransportPart transport)
        {
            return Observable.FromEvent<float>(handler => transport.Seeked += handler, handler => transport.Seeked -= handler);
        }
    }
}
