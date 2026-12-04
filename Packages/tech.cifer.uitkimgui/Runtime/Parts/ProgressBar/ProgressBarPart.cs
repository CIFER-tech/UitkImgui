using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class ProgressBarPart : ValuePart<float, string>
    {
        public UiValue<float> Min { get; }
        public UiValue<float> Max { get; }

        internal ProgressBarPart(Bindable<string> label, Bindable<float> min, Bindable<float> max, float initialValue)
            : base("ProgressBar", label, initialValue)
        {
            var bar = Root.Q<ProgressBar>("input");
            Min = BindProperty(min);
            Max = BindProperty(max);

            Value.AsObservable().CombineLatest(Min.AsObservable(), Max.AsObservable(), (value, minValue, maxValue) => (value, minValue, maxValue))
                .Subscribe(state =>
                {
                    // Min と Max を順に変える途中で逆になっても、範囲の端が入れ替わるだけにする
                    bar.lowValue = Mathf.Min(state.minValue, state.maxValue);
                    bar.highValue = Mathf.Max(state.minValue, state.maxValue);
                    bar.value = state.value;
                })
                .AddTo(Disposables);
            BindCurrent(
                () => ToPercentText(Value.Value, Min.Value, Max.Value),
                Value.AsUnitObservable(),
                Min.AsUnitObservable(),
                Max.AsUnitObservable());
        }

        private static string ToPercentText(float value, float min, float max)
        {
            var lowest = Mathf.Min(min, max);
            var highest = Mathf.Max(min, max);
            var ratio = Mathf.Approximately(highest, lowest) ? 0f : (value - lowest) / (highest - lowest);
            return Mathf.RoundToInt(ratio * 100f) + "%";
        }
    }
}
