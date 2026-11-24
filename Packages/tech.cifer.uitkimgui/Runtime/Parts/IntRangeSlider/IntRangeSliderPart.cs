using System;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    // Value の x が下限、y が上限
    public sealed class IntRangeSliderPart : ValuePart<Vector2Int, string>
    {
        private readonly MinMaxSlider slider;
        private readonly IntegerField lowerField;
        private readonly IntegerField upperField;

        public ReactiveProperty<int> Min { get; }
        public ReactiveProperty<int> Max { get; }

        internal IntRangeSliderPart(Bindable<string> label, Bindable<int> min, Bindable<int> max, Vector2Int initialValue)
            : base("IntRangeSlider", label, initialValue)
        {
            slider = Root.Q<MinMaxSlider>("input");
            lowerField = Root.Q<IntegerField>("lower");
            upperField = Root.Q<IntegerField>("upper");
            Min = BindProperty(min);
            Max = BindProperty(max);

            Min.CombineLatest(Max, (minValue, maxValue) => (minValue, maxValue))
                .Subscribe(limits =>
                {
                    slider.lowLimit = Mathf.Min(limits.minValue, limits.maxValue);
                    slider.highLimit = Mathf.Max(limits.minValue, limits.maxValue);
                    // UI だけが範囲に収まり、Value が範囲の外に残らないようにする
                    Value.Value = ClampToOrder(Value.Value.x, Value.Value.y);
                    ShowValue();
                })
                .AddTo(Disposables);
            // Value を直接書かれて範囲の外になったときも、UI と同じく範囲に収める
            Value.Subscribe(value =>
                {
                    var clamped = ClampToOrder(value.x, value.y);
                    if (clamped != value)
                    {
                        Value.Value = clamped;
                    }
                })
                .AddTo(Disposables);
            Value.Subscribe(_ => ShowValue()).AddTo(Disposables);

            slider.RegisterValueChangedCallback(changeEvent => SetValueFromSlider(changeEvent.newValue));
            lowerField.AddManipulator(NumberDragManipulator.ForInt(lowerField));
            upperField.AddManipulator(NumberDragManipulator.ForInt(upperField));
            lowerField.RegisterValueChangedCallback(changeEvent => SetValueFromUi(changeEvent.newValue, Value.Value.y));
            upperField.RegisterValueChangedCallback(changeEvent => SetValueFromUi(Value.Value.x, changeEvent.newValue));
            // 範囲に収める入れ子の通知で、古い値があとから届くので、通知された値ではなく今の Value から作る
            BindCurrent(Value.Select(_ => FormattableString.Invariant($"{Value.Value.x} - {Value.Value.y}")));
        }

        // MinMaxSlider は float なので、整数へ丸める。
        // バーを丸ごと動かしたとき、両端を別々に丸めると幅が 1 ずれるので、幅が同じなら、下限だけ丸めて幅を保つ
        internal void SetValueFromSlider(Vector2 sliderValue)
        {
            var lower = Mathf.RoundToInt(sliderValue.x);
            var currentWidth = Value.Value.y - Value.Value.x;
            var isMovedWhole = Mathf.Approximately(sliderValue.y - sliderValue.x, currentWidth);
            var upper = isMovedWhole ? lower + currentWidth : Mathf.RoundToInt(sliderValue.y);
            SetValueFromUi(lower, upper);
        }

        // 範囲の外の数値を入力されて Value が変わらないときは、Value が流れず、UI だけが入力のまま残る
        internal void SetValueFromUi(int lower, int upper)
        {
            Value.Value = ClampToOrder(lower, upper);
            ShowValue();
        }

        private void ShowValue()
        {
            slider.SetValueWithoutNotify(new Vector2(Value.Value.x, Value.Value.y));
            lowerField.SetValueWithoutNotify(Value.Value.x);
            upperField.SetValueWithoutNotify(Value.Value.y);
        }

        private Vector2Int ClampToOrder(int lower, int upper)
        {
            // Min と Max を順に変える途中で逆になっても、範囲の端が入れ替わるだけにする
            var lowest = Mathf.Min(Min.Value, Max.Value);
            var highest = Mathf.Max(Min.Value, Max.Value);
            var clampedLower = Mathf.Clamp(lower, lowest, highest);
            var clampedUpper = Mathf.Clamp(upper, clampedLower, highest);
            return new Vector2Int(clampedLower, clampedUpper);
        }
    }
}
