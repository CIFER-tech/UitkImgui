using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class ProgressBarPart : ValuePart<float, string>
    {
        public ReactiveProperty<float> Min { get; }
        public ReactiveProperty<float> Max { get; }

        internal ProgressBarPart(Bindable<string> label, Bindable<float> min, Bindable<float> max, float initialValue)
            : base("ProgressBar", label, initialValue)
        {
            var bar = Root.Q<ProgressBar>("input");
            Min = BindProperty(min);
            Max = BindProperty(max);

            Value.CombineLatest(Min, Max, (value, minValue, maxValue) => (value, minValue, maxValue))
                .Subscribe(state =>
                {
                    bar.lowValue = state.minValue;
                    bar.highValue = state.maxValue;
                    bar.value = state.value;
                })
                .AddTo(Disposables);
            BindCurrent(Value.CombineLatest(Min, Max, ToPercentText));
        }

        private static string ToPercentText(float value, float min, float max)
        {
            var ratio = Mathf.Approximately(max, min) ? 0f : (value - min) / (max - min);
            return Mathf.RoundToInt(ratio * 100f) + "%";
        }
    }
}
