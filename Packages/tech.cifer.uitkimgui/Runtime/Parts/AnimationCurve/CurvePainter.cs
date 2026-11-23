using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal static class CurvePainter
    {
        private const int SampleCount = 128;
        private const int GridLineCount = 4;
        private const float CurveLineWidth = 1.5f;
        private const float AxisLineWidth = 1f;
        private const float GridLineWidth = 1f;
        // 線の番号を整数に丸めるときの、浮動小数点の誤差の許容
        private const float IndexTolerance = 1e-4f;

        // UitkImgui.Tokens.uss の --uitkimgui-bg-button-active と同じ青。USS の変数は、描画の色へ渡せない
        private static readonly Color CurveColor = new Color32(91, 141, 239, 255);
        private static readonly Color AxisColor = new(1f, 1f, 1f, 0.45f);
        private static readonly Color GridColor = new(1f, 1f, 1f, 0.1f);

        // curve は 2 つ以上のキーを持つこと
        internal static void Draw(Painter2D painter, AnimationCurve curve, CurveViewport viewport, bool isGridVisible)
        {
            if (isGridVisible)
            {
                DrawGrid(painter, viewport);
            }
            DrawAxes(painter, viewport);

            // 最初のキーより前と、最後のキーより後ろには描かない。
            // 拡大したときに折れ線が粗くならないよう、見えている範囲だけを、同じ数の点で描く
            var beginTime = Mathf.Max(curve[0].time, viewport.BeginTime);
            var endTime = Mathf.Min(curve[curve.length - 1].time, viewport.EndTime);
            if (beginTime >= endTime)
            {
                return;
            }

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

        // 区切りのよい time と value の位置に、薄い線を引く
        private static void DrawGrid(Painter2D painter, CurveViewport viewport)
        {
            var area = viewport.Area;
            painter.lineWidth = GridLineWidth;
            painter.strokeColor = GridColor;

            var timeStep = CurveGrid.NiceStep(viewport.EndTime - viewport.BeginTime, GridLineCount);
            var firstTimeIndex = Mathf.CeilToInt(viewport.BeginTime / timeStep - IndexTolerance);
            var lastTimeIndex = Mathf.FloorToInt(viewport.EndTime / timeStep + IndexTolerance);
            for (var i = firstTimeIndex; i <= lastTimeIndex; i++)
            {
                var x = viewport.ToPosition(i * timeStep, 0f).x;
                DrawLine(painter, new Vector2(x, area.yMin), new Vector2(x, area.yMax));
            }

            var valueStep = CurveGrid.NiceStep(viewport.MaxValue - viewport.MinValue, GridLineCount);
            var firstValueIndex = Mathf.CeilToInt(viewport.MinValue / valueStep - IndexTolerance);
            var lastValueIndex = Mathf.FloorToInt(viewport.MaxValue / valueStep + IndexTolerance);
            for (var i = firstValueIndex; i <= lastValueIndex; i++)
            {
                var y = viewport.ToPosition(0f, i * valueStep).y;
                DrawLine(painter, new Vector2(area.xMin, y), new Vector2(area.xMax, y));
            }
        }

        // time = 0 と value = 0 の線。カーブの端で途切れると、カーブの一部に見えるので、枠の端まで引く
        private static void DrawAxes(Painter2D painter, CurveViewport viewport)
        {
            var area = viewport.Area;
            var origin = viewport.ToPosition(0f, 0f);
            painter.lineWidth = AxisLineWidth;
            painter.strokeColor = AxisColor;
            if (viewport.IsInPlotY(origin.y))
            {
                DrawLine(painter, new Vector2(area.xMin, origin.y), new Vector2(area.xMax, origin.y));
            }
            if (viewport.IsInPlotX(origin.x))
            {
                DrawLine(painter, new Vector2(origin.x, area.yMin), new Vector2(origin.x, area.yMax));
            }
        }

        private static void DrawLine(Painter2D painter, Vector2 from, Vector2 to)
        {
            painter.BeginPath();
            painter.MoveTo(from);
            painter.LineTo(to);
            painter.Stroke();
        }
    }
}
