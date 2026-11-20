using R3;

namespace UitkImgui
{
    public abstract class CurrentPart<TCurrent> : UIPart
    {
        private readonly ReactiveProperty<TCurrent> current = new();

        public ReadOnlyReactiveProperty<TCurrent> Current => current;

        private protected CurrentPart(string uxmlName, Bindable<string> label) : base(uxmlName, label)
        {
            Disposables.Add(current);
        }

        protected void SetCurrent(TCurrent value)
        {
            current.Value = value;
        }

        protected void BindCurrent(Observable<TCurrent> source)
        {
            source.Subscribe(SetCurrent).AddTo(Disposables);
        }
    }
}
