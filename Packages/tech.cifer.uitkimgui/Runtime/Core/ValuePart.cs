using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public abstract class ValuePart<TValue, TCurrent> : CurrentPart<TCurrent>
    {
        public ReactiveProperty<TValue> Value { get; }

        private protected ValuePart(string uxmlName, Bindable<string> label, TValue initialValue)
            : base(uxmlName, label)
        {
            Value = new ReactiveProperty<TValue>(initialValue);
            Disposables.Add(Value);
        }

        // UI の変更を Value へ、Value の変更を UI へ反映する (UI へ戻すときは変更イベントを出さない)
        protected void BindField(BaseField<TValue> field)
        {
            field.RegisterValueChangedCallback(changeEvent => Value.Value = changeEvent.newValue);
            Value.Subscribe(value => field.SetValueWithoutNotify(value)).AddTo(Disposables);
        }
    }
}
