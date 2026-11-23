using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    // キーの移動・追加・削除と、選んだキーのタンジェントの編集を受け持つ
    internal sealed class CurveEditor
    {
        private const float Padding = 10f;
        private const float KeyHitRadius = 8f;
        private const float HandleHitRadius = 7f;
        private const float HandleLength = 36f;
        // ハンドルがキーの真上・真下に来ると傾きが決まらないので、横に離しておく距離
        private const float MinHandleOffsetX = 2f;
        private const float KeyRadius = 4f;
        private const float HandleRadius = 3f;
        private const float HandleLineWidth = 1f;
        private const int DoubleClickCount = 2;
        private const float ZeroLabelHeight = 12f;
        private const float ZeroLabelMargin = 2f;

        private static readonly Color KeyColor = new(1f, 1f, 1f, 0.9f);
        private static readonly Color SelectedKeyColor = new(1f, 0.75f, 0.2f);
        private static readonly Color HandleColor = new(1f, 0.75f, 0.2f, 0.8f);

        private readonly VisualElement canvas;
        private readonly Label valueZeroLabel;
        private readonly Label timeZeroLabel;
        private readonly FloatField timeField;
        private readonly FloatField valueField;
        private readonly ReactiveProperty<AnimationCurve> curveProperty;
        private int selectedIndex = -1;
        private int activePointerId = -1;
        private bool isDraggingKey;
        private CurveTangentSide? draggedHandle;
        // ドラッグ中に軸が動くと、つかんだ点が指から離れるので、始めの範囲に止める
        private CurveViewport? frozenViewport;

        internal CurveEditor(
            VisualElement canvas, FloatField timeField, FloatField valueField, ReactiveProperty<AnimationCurve> curveProperty)
        {
            this.canvas = canvas;
            valueZeroLabel = canvas.Q<Label>("value-zero-label");
            timeZeroLabel = canvas.Q<Label>("time-zero-label");
            this.timeField = timeField;
            this.valueField = valueField;
            this.curveProperty = curveProperty;

            canvas.generateVisualContent += Draw;
            canvas.RegisterCallback<GeometryChangedEvent>(_ => Refresh());
            canvas.RegisterCallback<PointerDownEvent>(OnPointerDown);
            canvas.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            canvas.RegisterCallback<PointerUpEvent>(OnPointerUp);
            canvas.RegisterCallback<PointerCancelEvent>(OnPointerCancel);
            canvas.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);

            timeField.AddManipulator(NumberDragManipulator.ForFloat(timeField));
            valueField.AddManipulator(NumberDragManipulator.ForFloat(valueField));
            timeField.RegisterValueChangedCallback(changeEvent => EditSelectedKey(changeEvent.newValue, valueField.value));
            valueField.RegisterValueChangedCallback(changeEvent => EditSelectedKey(timeField.value, changeEvent.newValue));
            Refresh();
        }

        internal void Deselect()
        {
            selectedIndex = -1;
            Refresh();
        }

        internal void Refresh()
        {
            var curve = curveProperty.Value;
            if (curve == null || selectedIndex >= curve.length)
            {
                selectedIndex = -1;
            }

            var hasSelection = selectedIndex >= 0;
            timeField.SetEnabled(hasSelection);
            valueField.SetEnabled(hasSelection);
            timeField.SetValueWithoutNotify(hasSelection ? curve[selectedIndex].time : 0f);
            valueField.SetValueWithoutNotify(hasSelection ? curve[selectedIndex].value : 0f);
            ShowZeroLabels();
            canvas.MarkDirtyRepaint();
        }

        // 線だけでは、どれが 0 の線か分かりにくいので、数字を添える
        private void ShowZeroLabels()
        {
            var curve = curveProperty.Value;
            var area = canvas.contentRect;
            var isDrawable = curve != null && curve.length >= 2 && area.width > Padding * 2f && area.height > Padding * 2f;
            if (!isDrawable)
            {
                valueZeroLabel.style.display = DisplayStyle.None;
                timeZeroLabel.style.display = DisplayStyle.None;
                return;
            }

            var viewport = GetViewport();
            var plot = viewport.PlotArea;
            var origin = viewport.ToPosition(0f, 0f);

            valueZeroLabel.style.display = viewport.IsInPlotY(origin.y) ? DisplayStyle.Flex : DisplayStyle.None;
            // 左端は、最初のキーとハンドルが来るので、右端の線の上に置く
            valueZeroLabel.style.right = area.width - plot.xMax + ZeroLabelMargin;
            valueZeroLabel.style.top = origin.y - ZeroLabelHeight - ZeroLabelMargin;

            timeZeroLabel.style.display = viewport.IsInPlotX(origin.x) ? DisplayStyle.Flex : DisplayStyle.None;
            timeZeroLabel.style.left = origin.x + ZeroLabelMargin;
            timeZeroLabel.style.top = plot.yMin + ZeroLabelMargin;
        }

        private void EditSelectedKey(float time, float value)
        {
            if (selectedIndex < 0)
            {
                return;
            }
            curveProperty.Value = CurveKeyEditing.MoveKey(curveProperty.Value, selectedIndex, time, value, out selectedIndex);
        }

        private CurveViewport GetViewport()
        {
            return frozenViewport ?? CurveViewport.Fit(curveProperty.Value, canvas.contentRect, Padding);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            var curve = curveProperty.Value;
            if (activePointerId >= 0 || evt.button != 0 || curve == null || curve.length < 2)
            {
                return;
            }

            var viewport = GetViewport();
            var position = (Vector2)evt.localPosition;
            if (TryFindHandle(curve, viewport, position, out var side))
            {
                draggedHandle = side;
                BeginDrag(evt, viewport);
                return;
            }

            var keyIndex = FindKey(curve, viewport, position);
            if (keyIndex >= 0)
            {
                if (evt.clickCount == DoubleClickCount)
                {
                    selectedIndex = -1;
                    curveProperty.Value = CurveKeyEditing.RemoveKey(curve, keyIndex);
                    return;
                }
                selectedIndex = keyIndex;
                isDraggingKey = true;
                BeginDrag(evt, viewport);
                return;
            }

            if (evt.clickCount == DoubleClickCount)
            {
                var added = CurveKeyEditing.AddKey(curve, viewport.ToTimeValue(position).x, out var addedIndex);
                if (addedIndex >= 0)
                {
                    selectedIndex = addedIndex;
                    curveProperty.Value = added;
                }
                return;
            }
            Deselect();
        }

        private void BeginDrag(PointerDownEvent evt, CurveViewport viewport)
        {
            frozenViewport = viewport;
            activePointerId = evt.pointerId;
            canvas.CapturePointer(activePointerId);
            evt.StopPropagation();
            Refresh();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != activePointerId || frozenViewport == null)
            {
                return;
            }

            var curve = curveProperty.Value;
            var viewport = frozenViewport.Value;
            var position = (Vector2)evt.localPosition;
            if (isDraggingKey)
            {
                var timeValue = viewport.ToTimeValue(position);
                curveProperty.Value = CurveKeyEditing.MoveKey(curve, selectedIndex, timeValue.x, timeValue.y, out selectedIndex);
                return;
            }

            if (draggedHandle is { } side)
            {
                var key = curve[selectedIndex];
                var offset = position - viewport.ToPosition(key.time, key.value);
                offset.x = side == CurveTangentSide.In
                    ? Mathf.Min(offset.x, -MinHandleOffsetX)
                    : Mathf.Max(offset.x, MinHandleOffsetX);
                // 普段は前後をなめらかにつなぎ、Alt を押している間だけ、片側だけ動かす
                curveProperty.Value = CurveKeyEditing.SetTangent(curve, selectedIndex, side, viewport.ToSlope(offset), !evt.altKey);
            }
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId == activePointerId && evt.button == 0)
            {
                EndDrag();
            }
        }

        private void OnPointerCancel(PointerCancelEvent evt)
        {
            if (evt.pointerId == activePointerId)
            {
                EndDrag();
            }
        }

        // 他の要素にキャプチャを奪われたときも、ドラッグを終える
        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == activePointerId)
            {
                EndDrag();
            }
        }

        private void EndDrag()
        {
            // ReleasePointer が出す PointerCaptureOutEvent で、終了処理が 2 回走らないようにする
            var releasedPointerId = activePointerId;
            activePointerId = -1;
            isDraggingKey = false;
            draggedHandle = null;
            frozenViewport = null;
            if (canvas.HasPointerCapture(releasedPointerId))
            {
                canvas.ReleasePointer(releasedPointerId);
            }
            // 範囲を止めていたぶん、離したところで合わせ直す
            Refresh();
        }

        private int FindKey(AnimationCurve curve, CurveViewport viewport, Vector2 position)
        {
            var nearestIndex = -1;
            var nearestDistance = KeyHitRadius;
            for (var i = 0; i < curve.length; i++)
            {
                var distance = Vector2.Distance(position, viewport.ToPosition(curve[i].time, curve[i].value));
                if (distance <= nearestDistance)
                {
                    nearestIndex = i;
                    nearestDistance = distance;
                }
            }
            return nearestIndex;
        }

        // ハンドルを出しているのは、選んだキーだけ
        private bool TryFindHandle(AnimationCurve curve, CurveViewport viewport, Vector2 position, out CurveTangentSide side)
        {
            side = CurveTangentSide.In;
            if (selectedIndex < 0)
            {
                return false;
            }

            var key = curve[selectedIndex];
            var inDistance = Vector2.Distance(position, GetHandlePosition(key, viewport, CurveTangentSide.In));
            var outDistance = Vector2.Distance(position, GetHandlePosition(key, viewport, CurveTangentSide.Out));
            if (Mathf.Min(inDistance, outDistance) > HandleHitRadius)
            {
                return false;
            }
            side = inDistance <= outDistance ? CurveTangentSide.In : CurveTangentSide.Out;
            return true;
        }

        private static Vector2 GetHandlePosition(Keyframe key, CurveViewport viewport, CurveTangentSide side)
        {
            var keyPosition = viewport.ToPosition(key.time, key.value);
            if (side == CurveTangentSide.In)
            {
                return keyPosition - viewport.ToHandleOffset(key.inTangent, HandleLength);
            }
            return keyPosition + viewport.ToHandleOffset(key.outTangent, HandleLength);
        }

        private void Draw(MeshGenerationContext context)
        {
            var curve = curveProperty.Value;
            var area = canvas.contentRect;
            if (curve == null || curve.length < 2 || area.width <= Padding * 2f || area.height <= Padding * 2f)
            {
                return;
            }

            var viewport = GetViewport();
            var painter = context.painter2D;
            CurvePainter.Draw(painter, curve, viewport, true);
            for (var i = 0; i < curve.length; i++)
            {
                var isSelected = i == selectedIndex;
                if (isSelected)
                {
                    DrawHandles(painter, curve[i], viewport);
                }
                FillCircle(painter, viewport.ToPosition(curve[i].time, curve[i].value), KeyRadius, isSelected ? SelectedKeyColor : KeyColor);
            }
        }

        private static void DrawHandles(Painter2D painter, Keyframe key, CurveViewport viewport)
        {
            var keyPosition = viewport.ToPosition(key.time, key.value);
            var inPosition = GetHandlePosition(key, viewport, CurveTangentSide.In);
            var outPosition = GetHandlePosition(key, viewport, CurveTangentSide.Out);

            painter.lineWidth = HandleLineWidth;
            painter.strokeColor = HandleColor;
            painter.BeginPath();
            painter.MoveTo(inPosition);
            painter.LineTo(keyPosition);
            painter.LineTo(outPosition);
            painter.Stroke();
            FillCircle(painter, inPosition, HandleRadius, HandleColor);
            FillCircle(painter, outPosition, HandleRadius, HandleColor);
        }

        private static void FillCircle(Painter2D painter, Vector2 center, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, 0f, 360f);
            painter.Fill();
        }
    }
}
