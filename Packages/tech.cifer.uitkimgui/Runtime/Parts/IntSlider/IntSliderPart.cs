using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class IntSliderPart : ValuePart<int, string>
    {
        public ReactiveProperty<int> Min { get; }
        public ReactiveProperty<int> Max { get; }

        internal IntSliderPart(Bindable<string> label, Bindable<int> min, Bindable<int> max, int initialValue)
            : base("IntSlider", label, initialValue)
        {
            var slider = Root.Q<SliderInt>("input");
            Min = BindProperty(min);
            Max = BindProperty(max);

            Min.CombineLatest(Max, (minValue, maxValue) => (minValue, maxValue))
                .Subscribe(range =>
                {
                    // Min と Max を順に変える途中で逆になっても、範囲の端が入れ替わるだけにする
                    var lowest = Mathf.Min(range.minValue, range.maxValue);
                    var highest = Mathf.Max(range.minValue, range.maxValue);
                    slider.lowValue = lowest;
                    slider.highValue = highest;
                    // UI だけが範囲に収まり、Value が範囲の外に残らないようにする
                    Value.Value = Mathf.Clamp(Value.Value, lowest, highest);
                    slider.SetValueWithoutNotify(Value.Value);
                })
                .AddTo(Disposables);
            // Value を直接書かれて範囲の外になったときも、UI と同じく範囲に収める
            Value.Subscribe(value =>
                {
                    var clamped = Mathf.Clamp(value, Mathf.Min(Min.Value, Max.Value), Mathf.Max(Min.Value, Max.Value));
                    if (clamped != value)
                    {
                        Value.Value = clamped;
                    }
                })
                .AddTo(Disposables);
            BindField(slider);
            // 範囲に収める入れ子の通知で、古い値があとから届くので、通知された値ではなく今の Value から作る
            BindCurrent(Value.Select(_ => Value.Value.ToString()));
        }
    }
}
