using R3;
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
                    slider.lowValue = range.minValue;
                    slider.highValue = range.maxValue;
                    slider.SetValueWithoutNotify(Value.Value);
                })
                .AddTo(Disposables);
            BindField(slider);
            BindCurrent(Value.Select(value => value.ToString()));
        }
    }
}
