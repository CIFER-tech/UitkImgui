using System.Globalization;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class SliderPart : ValuePart<float, string>
    {
        public ReactiveProperty<float> Min { get; }
        public ReactiveProperty<float> Max { get; }

        internal SliderPart(Bindable<string> label, Bindable<float> min, Bindable<float> max, float initialValue)
            : base("Slider", label, initialValue)
        {
            var slider = Root.Q<Slider>("input");
            Min = BindProperty(min);
            Max = BindProperty(max);

            // 範囲を変えると UI が値を丸めるので、範囲のあとで値を入れ直す
            Min.CombineLatest(Max, (minValue, maxValue) => (minValue, maxValue))
                .Subscribe(range =>
                {
                    slider.lowValue = range.minValue;
                    slider.highValue = range.maxValue;
                    // UI だけが範囲に収まり、Value が範囲の外に残らないようにする
                    Value.Value = Mathf.Clamp(Value.Value, range.minValue, range.maxValue);
                    slider.SetValueWithoutNotify(Value.Value);
                })
                .AddTo(Disposables);
            BindField(slider);
            BindCurrent(Value.Select(value => value.ToString("0.###", CultureInfo.InvariantCulture)));
        }
    }
}
