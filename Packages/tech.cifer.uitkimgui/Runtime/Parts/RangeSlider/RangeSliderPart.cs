using System;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    // Value の x が下限、y が上限
    public sealed class RangeSliderPart : ValuePart<Vector2, string>
    {
        public ReactiveProperty<float> Min { get; }
        public ReactiveProperty<float> Max { get; }

        internal RangeSliderPart(Bindable<string> label, Bindable<float> min, Bindable<float> max, Vector2 initialValue)
            : base("RangeSlider", label, initialValue)
        {
            var slider = Root.Q<MinMaxSlider>("input");
            var lowerField = Root.Q<FloatField>("lower");
            var upperField = Root.Q<FloatField>("upper");
            Min = BindProperty(min);
            Max = BindProperty(max);

            Min.CombineLatest(Max, (minValue, maxValue) => (minValue, maxValue))
                .Subscribe(limits =>
                {
                    slider.lowLimit = limits.minValue;
                    slider.highLimit = limits.maxValue;
                    // UI だけが範囲に収まり、Value が範囲の外に残らないようにする
                    Value.Value = ClampToOrder(Value.Value.x, Value.Value.y);
                    slider.SetValueWithoutNotify(Value.Value);
                })
                .AddTo(Disposables);
            BindField(slider);

            Value.Subscribe(value =>
                {
                    lowerField.SetValueWithoutNotify(value.x);
                    upperField.SetValueWithoutNotify(value.y);
                })
                .AddTo(Disposables);
            lowerField.RegisterValueChangedCallback(changeEvent => Value.Value = ClampToOrder(changeEvent.newValue, Value.Value.y));
            upperField.RegisterValueChangedCallback(changeEvent => Value.Value = ClampToOrder(Value.Value.x, changeEvent.newValue));
            BindCurrent(Value.Select(value => FormattableString.Invariant($"{value.x:0.###} - {value.y:0.###}")));
        }

        private Vector2 ClampToOrder(float lower, float upper)
        {
            var clampedLower = Mathf.Clamp(lower, Min.Value, Max.Value);
            var clampedUpper = Mathf.Clamp(upper, clampedLower, Max.Value);
            return new Vector2(clampedLower, clampedUpper);
        }
    }
}
