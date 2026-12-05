using System;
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

        // 通知したあとに書き戻すと、購読側も書き戻す場合に繰り返しが止まらないので、比べる前に直す。引数は今の値と入れる値
        internal Func<T, T, T> Coerce { private get; set; }

        public new T Value
        {
            get => currentValue;
            set
            {
                var next = Coerced(value);
                if (EqualityComparer<T>.Default.Equals(currentValue, next))
                {
                    return;
                }
                currentValue = next;
                Publish(next);
            }
        }

        public void SetValueWithoutNotify(T value)
        {
            currentValue = Coerced(value);
        }

        private protected override T GetValue()
        {
            return currentValue;
        }

        private T Coerced(T value)
        {
            return Coerce == null ? value : Coerce(currentValue, value);
        }
    }
}
