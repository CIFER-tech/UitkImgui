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

            void ShowBar()
            {
                // Min と Max を順に変える途中で逆になっても、範囲の端が入れ替わるだけにする
                bar.lowValue = Mathf.Min(Min.Value, Max.Value);
                bar.highValue = Mathf.Max(Min.Value, Max.Value);
                bar.value = Value.Value;
            }

            Disposables.Add(Value.Subscribe(_ => ShowBar()));
            Disposables.Add(Min.Subscribe(_ => ShowBar()));
            Disposables.Add(Max.Subscribe(_ => ShowBar()));
            BindCurrent(() => ToPercentText(Value.Value, Min.Value, Max.Value));
            RefreshCurrentOn(Value);
            RefreshCurrentOn(Min);
            RefreshCurrentOn(Max);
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
