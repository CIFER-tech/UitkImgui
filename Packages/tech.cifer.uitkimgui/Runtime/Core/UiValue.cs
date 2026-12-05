using System.Collections.Generic;

namespace UitkImgui
{
    public sealed class UiValue<T> : ReadOnlyUiValue<T>
    {
        private T currentValue;

        public UiValue() : this(default)
        {
        }

        public UiValue(T initialValue)
        {
            currentValue = initialValue;
        }

        public new T Value
        {
            get => currentValue;
            set
            {
                if (EqualityComparer<T>.Default.Equals(currentValue, value))
                {
                    return;
                }
                currentValue = value;
                Publish(value);
            }
        }

        public void SetValueWithoutNotify(T value)
        {
            currentValue = value;
        }

        private protected override T GetValue()
        {
            return currentValue;
        }
    }
}
