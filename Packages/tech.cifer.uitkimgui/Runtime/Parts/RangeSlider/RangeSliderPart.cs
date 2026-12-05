using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    // Value の x が下限、y が上限
    public sealed class RangeSliderPart : ValuePart<Vector2, string>
    {
        private readonly FloatField lowerField;
        private readonly FloatField upperField;

        public UiValue<float> Min { get; }
        public UiValue<float> Max { get; }

        internal RangeSliderPart(Bindable<string> label, Bindable<float> min, Bindable<float> max, Vector2 initialValue)
            : base("RangeSlider", label, initialValue)
        {
            var slider = Root.Q<MinMaxSlider>("input");
            lowerField = Root.Q<FloatField>("lower");
            upperField = Root.Q<FloatField>("upper");
            Min = BindProperty(min);
            Max = BindProperty(max);

            void ApplyLimits()
            {
                slider.lowLimit = Mathf.Min(Min.Value, Max.Value);
                slider.highLimit = Mathf.Max(Min.Value, Max.Value);
                // UI だけが範囲に収まり、Value が範囲の外に残らないようにする
                Value.Value = ClampToOrder(Value.Value.x, Value.Value.y);
                slider.SetValueWithoutNotify(Value.Value);
            }

            Disposables.Add(Min.Subscribe(_ => ApplyLimits()));
            Disposables.Add(Max.Subscribe(_ => ApplyLimits()));
            // Value を直接書かれて範囲の外になったときも、UI と同じく範囲に収める
            Disposables.Add(Value.Subscribe(value =>
            {
                var clamped = ClampToOrder(value.x, value.y);
                if (clamped != value)
                {
                    Value.Value = clamped;
                }
            }));
            BindField(slider);

            lowerField.AddManipulator(NumberDragManipulator.ForFloat(lowerField));
            upperField.AddManipulator(NumberDragManipulator.ForFloat(upperField));
            Disposables.Add(Value.Subscribe(_ => ShowFieldValues()));
            lowerField.RegisterValueChangedCallback(changeEvent => SetValueFromField(changeEvent.newValue, Value.Value.y));
            upperField.RegisterValueChangedCallback(changeEvent => SetValueFromField(Value.Value.x, changeEvent.newValue));
            BindCurrent(() => FormattableString.Invariant($"{Value.Value.x:0.###} - {Value.Value.y:0.###}"));
            RefreshCurrentOn(Value);
        }

        // 範囲の外の数値を入力されて Value が変わらないときは、Value が流れず、欄だけが入力のまま残る
        private void SetValueFromField(float lower, float upper)
        {
            Value.Value = ClampToOrder(lower, upper);
            ShowFieldValues();
        }

        private void ShowFieldValues()
        {
            lowerField.SetValueWithoutNotify(Value.Value.x);
            upperField.SetValueWithoutNotify(Value.Value.y);
        }

        private Vector2 ClampToOrder(float lower, float upper)
        {
            // Min と Max を順に変える途中で逆になっても、範囲の端が入れ替わるだけにする
            var lowest = Mathf.Min(Min.Value, Max.Value);
            var highest = Mathf.Max(Min.Value, Max.Value);
            var clampedLower = Mathf.Clamp(lower, lowest, highest);
            var clampedUpper = Mathf.Clamp(upper, clampedLower, highest);
            return new Vector2(clampedLower, clampedUpper);
        }
    }
}
