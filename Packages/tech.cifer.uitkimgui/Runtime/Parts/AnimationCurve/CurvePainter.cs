using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal static class CurvePainter
    {
        private const int SampleCount = 128;
        private const float CurveLineWidth = 1.5f;
        private const float ZeroLineWidth = 1f;

        // UitkImgui.Tokens.uss の --uitkimgui-bg-button-active と同じ青。USS の変数は、描画の色へ渡せない
        private static readonly Color CurveColor = new Color32(91, 141, 239, 255);
        private static readonly Color ZeroLineColor = new(1f, 1f, 1f, 0.45f);

        // curve は 2 つ以上のキーを持つこと
        internal static void Draw(Painter2D painter, AnimationCurve curve, CurveViewport viewport)
        {
            var beginTime = curve[0].time;
            var endTime = curve[curve.length - 1].time;
            DrawZeroLine(painter, viewport, beginTime);

            painter.lineWidth = CurveLineWidth;
            painter.strokeColor = CurveColor;
            painter.BeginPath();
            for (var i = 0; i <= SampleCount; i++)
            {
                var time = Mathf.Lerp(beginTime, endTime, i / (float)SampleCount);
                var position = viewport.ToPosition(time, curve.Evaluate(time));
                if (i == 0)
                {
                    painter.MoveTo(position);
                }
                else
                {
                    painter.LineTo(position);
                }
            }
            painter.Stroke();
        }

        private static void DrawZeroLine(Painter2D painter, CurveViewport viewport, float time)
        {
            var plot = viewport.PlotArea;
            var area = viewport.Area;
            var y = viewport.ToPosition(time, 0f).y;
            if (y < plot.yMin || y > plot.yMax)
            {
                return;
            }

            painter.lineWidth = ZeroLineWidth;
            painter.strokeColor = ZeroLineColor;
            painter.BeginPath();
            // カーブの両端で途切れると、カーブの一部に見えるので、枠の端まで引く
            painter.MoveTo(new Vector2(area.xMin, y));
            painter.LineTo(new Vector2(area.xMax, y));
            painter.Stroke();
        }
    }
}
