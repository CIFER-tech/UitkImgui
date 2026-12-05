using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    // フォントに字形があるか分からないので、記号は文字ではなく図形で描く
    internal sealed class ShapeIcon : VisualElement
    {
        private const float SizeRatio = 0.6f;
        private const float BarWidthRatio = 0.18f;

        private ShapeIconKind kind;

        internal ShapeIconKind Kind
        {
            get => kind;
            set
            {
                if (kind == value)
                {
                    return;
                }
                kind = value;
                MarkDirtyRepaint();
            }
        }

        internal ShapeIcon(ShapeIconKind initialKind)
        {
            kind = initialKind;
            pickingMode = PickingMode.Ignore;
            AddToClassList("uitkimgui-icon");
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            var size = Mathf.Min(contentRect.width, contentRect.height) * SizeRatio;
            if (size <= 0f)
            {
                return;
            }

            var left = contentRect.center.x - size / 2f;
            var top = contentRect.center.y - size / 2f;
            var painter = context.painter2D;
            painter.fillColor = resolvedStyle.color;
            painter.strokeColor = resolvedStyle.color;
            var barWidth = size * BarWidthRatio;

            switch (kind)
            {
                case ShapeIconKind.Play:
                    FillTriangle(painter, left, top, size, size, true);
                    break;
                case ShapeIconKind.Pause:
                    FillBar(painter, left, top, size * 0.3f, size);
                    FillBar(painter, left + size * 0.7f, top, size * 0.3f, size);
                    break;
                case ShapeIconKind.ToStart:
                    FillBar(painter, left, top, barWidth, size);
                    FillTriangle(painter, left + barWidth, top, size - barWidth, size, false);
                    break;
                case ShapeIconKind.StepBack:
                    FillTriangle(painter, left, top, size - barWidth, size, false);
                    FillBar(painter, left + size - barWidth, top, barWidth, size);
                    break;
                case ShapeIconKind.StepForward:
                    FillBar(painter, left, top, barWidth, size);
                    FillTriangle(painter, left + barWidth, top, size - barWidth, size, true);
                    break;
                case ShapeIconKind.Loop:
                    StrokeLoop(painter, contentRect.center, size);
                    break;
                case ShapeIconKind.Record:
                    FillCircle(painter, contentRect.center, size / 2f);
                    break;
                case ShapeIconKind.Stop:
                    FillBar(painter, left, top, size, size);
                    break;
            }
        }

        private static void FillBar(Painter2D painter, float left, float top, float width, float height)
        {
            painter.BeginPath();
            painter.MoveTo(new Vector2(left, top));
            painter.LineTo(new Vector2(left + width, top));
            painter.LineTo(new Vector2(left + width, top + height));
            painter.LineTo(new Vector2(left, top + height));
            painter.ClosePath();
            painter.Fill();
        }

        private static void FillCircle(Painter2D painter, Vector2 center, float radius)
        {
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Fill();
        }

        private static void FillTriangle(Painter2D painter, float left, float top, float width, float height, bool isPointingRight)
        {
            var baseX = isPointingRight ? left : left + width;
            var tipX = isPointingRight ? left + width : left;
            painter.BeginPath();
            painter.MoveTo(new Vector2(baseX, top));
            painter.LineTo(new Vector2(tipX, top + height / 2f));
            painter.LineTo(new Vector2(baseX, top + height));
            painter.ClosePath();
            painter.Fill();
        }

        private static void StrokeLoop(Painter2D painter, Vector2 center, float size)
        {
            var radius = size / 2f - 1f;
            painter.lineWidth = Mathf.Max(1.5f, size * 0.16f);
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(-60f), Angle.Degrees(240f));
            painter.Stroke();

            var tip = center + new Vector2(Mathf.Cos(-60f * Mathf.Deg2Rad), Mathf.Sin(-60f * Mathf.Deg2Rad)) * radius;
            var headSize = size * 0.32f;
            painter.BeginPath();
            painter.MoveTo(tip + new Vector2(-headSize, -headSize * 0.1f));
            painter.LineTo(tip + new Vector2(headSize * 0.7f, -headSize * 0.5f));
            painter.LineTo(tip + new Vector2(headSize * 0.3f, headSize * 0.8f));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
