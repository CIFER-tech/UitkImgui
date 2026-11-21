using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class AnimationCurvePart : ValuePart<AnimationCurve, string>
    {
        private const int SampleCount = 64;
        private const float LineWidth = 1.5f;
        private const float Padding = 4f;

        private static readonly Color CurveColor = new(0.4f, 0.8f, 1f);
        private static readonly Color ZeroLineColor = new(1f, 1f, 1f, 0.25f);

        private readonly VisualElement canvas;

        internal AnimationCurvePart(Bindable<string> label, AnimationCurve initialCurve)
            : base("AnimationCurve", label, initialCurve)
        {
            canvas = Root.Q("canvas");
            canvas.generateVisualContent += DrawCurve;
            Value.Subscribe(_ => Refresh()).AddTo(Disposables);
        }

        // AnimationCurve を同じインスタンスのまま書き換えたときは、Value が通知されないので自分で呼ぶ
        public void Refresh()
        {
            var curve = Value.Value;
            SetCurrent(curve != null ? curve.length + " keys" : "0 keys");
            canvas.MarkDirtyRepaint();
        }

        private void DrawCurve(MeshGenerationContext context)
        {
            var curve = Value.Value;
            if (curve == null || curve.length < 2)
            {
                return;
            }

            // 描画の座標は枠の左上が原点なので、枠線や余白のぶん、中身の領域の位置を足す
            var area = canvas.contentRect;
            var beginTime = curve[0].time;
            var endTime = curve[curve.length - 1].time;
            if (area.width <= Padding * 2f || area.height <= Padding * 2f || endTime <= beginTime)
            {
                return;
            }

            FindValueRange(curve, beginTime, endTime, out var minValue, out var maxValue);
            var valueSpan = Mathf.Max(maxValue - minValue, Mathf.Epsilon);

            var painter = context.painter2D;
            painter.lineWidth = LineWidth;
            painter.strokeColor = CurveColor;
            painter.BeginPath();
            for (var i = 0; i <= SampleCount; i++)
            {
                var ratio = i / (float)SampleCount;
                var value = curve.Evaluate(Mathf.Lerp(beginTime, endTime, ratio));
                var x = area.x + Mathf.Lerp(Padding, area.width - Padding, ratio);
                var y = area.y + Mathf.Lerp(area.height - Padding, Padding, (value - minValue) / valueSpan);
                if (i == 0)
                {
                    painter.MoveTo(new Vector2(x, y));
                }
                else
                {
                    painter.LineTo(new Vector2(x, y));
                }
            }
            painter.Stroke();

            DrawZeroLine(painter, area, minValue, valueSpan);
        }

        private static void DrawZeroLine(Painter2D painter, Rect area, float minValue, float valueSpan)
        {
            var zeroRatio = (0f - minValue) / valueSpan;
            if (zeroRatio < 0f || zeroRatio > 1f)
            {
                return;
            }

            var y = area.y + Mathf.Lerp(area.height - Padding, Padding, zeroRatio);
            painter.lineWidth = 1f;
            painter.strokeColor = ZeroLineColor;
            painter.BeginPath();
            painter.MoveTo(new Vector2(area.x + Padding, y));
            painter.LineTo(new Vector2(area.x + area.width - Padding, y));
            painter.Stroke();
        }

        private static void FindValueRange(AnimationCurve curve, float beginTime, float endTime, out float minValue, out float maxValue)
        {
            minValue = float.MaxValue;
            maxValue = float.MinValue;
            for (var i = 0; i <= SampleCount; i++)
            {
                var value = curve.Evaluate(Mathf.Lerp(beginTime, endTime, i / (float)SampleCount));
                minValue = Mathf.Min(minValue, value);
                maxValue = Mathf.Max(maxValue, value);
            }
        }
    }
}
