using System;

namespace UitkImgui
{
    public abstract class CurrentPart<TCurrent> : UIPart
    {
        private readonly LazyCurrent<TCurrent> current = new();

        public ReadOnlyUiValue<TCurrent> Current => current;

        private protected CurrentPart(string uxmlName, Bindable<string> label) : base(uxmlName, label)
        {
            Disposables.Add(current);
        }

        protected void SetCurrent(TCurrent value)
        {
            current.Set(value);
        }

        // 整形で確保しない値用。整形が要るものは、format を取る方を使う
        private protected void BindCurrent(ReadOnlyUiValue<TCurrent> source)
        {
            Disposables.Add(source.Subscribe(SetCurrent));
        }

        // 整形で確保するものは、読まれるまで format を呼ばない。結果が変わるかもしれない値は、RefreshCurrentOn で伝える
        private protected void BindCurrent(Func<TCurrent> format)
        {
            current.BindFormat(format);
        }

        private protected void RefreshCurrentOn<TTrigger>(ReadOnlyUiValue<TTrigger> trigger)
        {
            Disposables.Add(trigger.Subscribe(_ => current.MarkStale()));
        }
    }
}
