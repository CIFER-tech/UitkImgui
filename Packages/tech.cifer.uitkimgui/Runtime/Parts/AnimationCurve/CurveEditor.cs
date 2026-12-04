using System;
using R3;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UitkImgui
{
    // キーの移動・追加・削除、選んだキーのタンジェントの編集、表示範囲の拡大縮小と移動を受け持つ
    internal sealed class CurveEditor : IDisposable
    {
        private const float KeyHitRadius = 8f;
        private const float HandleHitRadius = 7f;
        private const float HandleLength = 36f;
        // ハンドルがキーの真上・真下に来ると傾きが決まらないので、横に離しておく距離
        private const float MinHandleOffsetX = 2f;
        private const float KeyRadius = 4f;
        private const float HandleRadius = 3f;
        private const float HandleLineWidth = 1f;
        private const int DoubleClickCount = 2;
        private const float OriginLabelMargin = 2f;
        private const float ZoomStepFactor = 1.15f;

        // 左右は、線を枠の端まで届かせるため 0 (端のキーの点は、半分が枠で切れる)。上下は、原点の「0」を軸の左下に収める大きさ
        private static readonly Vector2 Padding = new(0f, 14f);
        private static readonly Color KeyColor = new(1f, 1f, 1f, 0.9f);
        private static readonly Color SelectedKeyColor = new(1f, 0.75f, 0.2f);
        private static readonly Color HandleColor = new(1f, 0.75f, 0.2f, 0.8f);

        private readonly VisualElement canvas;
        private readonly Label originLabel;
        private readonly FloatField timeField;
        private readonly FloatField valueField;
        private readonly ReactiveProperty<AnimationCurve> curveProperty;
        private readonly AnchoredOverlay overlay;
        private readonly InputAction zoomAction;
        private readonly InputAction panAction;
        private int selectedIndex = -1;
        private int activePointerId = -1;
        private bool isDraggingKey;
        private CurveTangentSide? draggedHandle;
        // 開いたときだけカーブに合わせ、あとは、拡大縮小と移動の操作でだけ変わる
        private CurveViewport? viewport;
        private bool isPointerInside;
        private bool isPanning;
        private Vector2 pointerPosition;
        // つかんだ点 (キーやハンドルの中心) は、押した位置から少しずれていることがあるので、最初の移動で飛ばないよう、そのずれを覚える
        private Vector2 grabOffset;

        internal CurveEditor(
            VisualElement canvas,
            FloatField timeField,
            FloatField valueField,
            ReactiveProperty<AnimationCurve> curveProperty,
            AnchoredOverlay overlay)
        {
            this.canvas = canvas;
            originLabel = canvas.Q<Label>("origin-label");
            this.timeField = timeField;
            this.valueField = valueField;
            this.curveProperty = curveProperty;
            this.overlay = overlay;

            canvas.generateVisualContent += Draw;
            canvas.RegisterCallback<GeometryChangedEvent>(_ => Refresh());
            canvas.RegisterCallback<PointerEnterEvent>(OnPointerEnter);
            canvas.RegisterCallback<PointerLeaveEvent>(OnPointerLeave);
            canvas.RegisterCallback<PointerDownEvent>(OnPointerDown);
            canvas.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            canvas.RegisterCallback<PointerUpEvent>(OnPointerUp);
            canvas.RegisterCallback<PointerCancelEvent>(OnPointerCancel);
            canvas.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);

            overlay.Closed += ReleaseInteraction;
            zoomAction = UI.CurveZoomAction;
            if (zoomAction != null)
            {
                zoomAction.performed += OnZoomPerformed;
            }
            panAction = UI.CurvePanAction;
            if (panAction != null)
            {
                panAction.performed += OnPanPerformed;
                panAction.canceled += OnPanCanceled;
            }

            timeField.AddManipulator(NumberDragManipulator.ForFloat(timeField));
            valueField.AddManipulator(NumberDragManipulator.ForFloat(valueField));
            timeField.RegisterValueChangedCallback(changeEvent => EditSelectedKey(changeEvent.newValue, valueField.value));
            valueField.RegisterValueChangedCallback(changeEvent => EditSelectedKey(timeField.value, changeEvent.newValue));
            Refresh();
        }

        public void Dispose()
        {
            if (zoomAction != null)
            {
                zoomAction.performed -= OnZoomPerformed;
            }
            if (panAction != null)
            {
                panAction.performed -= OnPanPerformed;
                panAction.canceled -= OnPanCanceled;
            }
            overlay.Closed -= ReleaseInteraction;

            // canceled の購読は、もう外れているので、パンの途中のキャプチャは、ここで解放する
            ReleaseInteraction();
        }

        // 閉じられたあと (破棄を含む) も、ポインタを捕まえたままにせず、隠れたキャンバスの上で、移動を処理し続けない
        private void ReleaseInteraction()
        {
            EndPan();
            var capturedPointerId = activePointerId;
            activePointerId = -1;
            isDraggingKey = false;
            draggedHandle = null;
            if (capturedPointerId >= 0 && canvas.HasPointerCapture(capturedPointerId))
            {
                canvas.ReleasePointer(capturedPointerId);
            }
        }

        // パネルを開くたびに、選択を外し、表示範囲をカーブに合わせ直す
        internal void Open()
        {
            selectedIndex = -1;
            isPointerInside = false;
            viewport = FitToCurve();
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
            ShowOriginLabel();
            canvas.MarkDirtyRepaint();
        }

        private CurveViewport? FitToCurve()
        {
            var curve = curveProperty.Value;
            if (curve == null || curve.length < CurveKeyEditing.MinKeyCount)
            {
                return null;
            }
            return CurveViewport.Fit(curve, canvas.contentRect, Padding);
        }

        // ウィンドウの大きさが変わったり、開いた直後でレイアウト前だったりするので、領域は呼ぶたびに今の大きさに合わせる
        private CurveViewport GetViewport()
        {
            viewport ??= FitToCurve();
            return viewport.Value.WithArea(canvas.contentRect);
        }

        private void ShowOriginLabel()
        {
            var curve = curveProperty.Value;
            var area = canvas.contentRect;
            var isDrawable = curve != null && curve.length >= CurveKeyEditing.MinKeyCount && area.width > Padding.x * 2f && area.height > Padding.y * 2f;
            if (!isDrawable)
            {
                originLabel.style.display = DisplayStyle.None;
                return;
            }

            var currentViewport = GetViewport();
            var origin = currentViewport.ToPosition(0f, 0f);
            var isOriginVisible = currentViewport.IsInPlotX(origin.x) && currentViewport.IsInPlotY(origin.y);
            originLabel.style.display = isOriginVisible ? DisplayStyle.Flex : DisplayStyle.None;
            // 原点の右上には、カーブとキーが来るので、左下に置く。
            // origin は枠線を含む座標だが、絶対配置の right と top は、枠の内側から測るので、枠の太さを引く
            var originInsideBorder = origin - new Vector2(canvas.resolvedStyle.borderLeftWidth, canvas.resolvedStyle.borderTopWidth);
            originLabel.style.right = area.width - originInsideBorder.x + OriginLabelMargin;
            originLabel.style.top = originInsideBorder.y + OriginLabelMargin;
        }

        private void EditSelectedKey(float time, float value)
        {
            if (selectedIndex < 0)
            {
                return;
            }
            curveProperty.Value = CurveKeyEditing.MoveKey(curveProperty.Value, selectedIndex, time, value, out selectedIndex);
        }

        private void OnPointerEnter(PointerEnterEvent evt)
        {
            isPointerInside = true;
            pointerPosition = evt.localPosition;
        }

        private void OnPointerLeave(PointerLeaveEvent evt)
        {
            isPointerInside = false;
        }

        // 値の大きさは環境で違うので、向きだけを使い、ポインタの下の点を動かさずに拡大縮小する
        private void OnZoomPerformed(InputAction.CallbackContext context)
        {
            // 割り当て先は、スクロール (Vector2) のほか、キーやトリガ (float) でもよい。ほかの型は、読めないので無視する
            float scrollY;
            if (context.valueType == typeof(Vector2))
            {
                scrollY = context.ReadValue<Vector2>().y;
            }
            else if (context.valueType == typeof(float))
            {
                scrollY = context.ReadValue<float>();
            }
            else
            {
                return;
            }
            var isEditable = curveProperty.Value is { length: >= CurveKeyEditing.MinKeyCount };
            // ドラッグの最中に範囲が変わると、つかんだ点のずれ (grabOffset) が合わなくなり、キーが飛ぶ
            var isDragging = activePointerId >= 0;
            if (!overlay.IsOpen || !isPointerInside || scrollY == 0f || !isEditable || isDragging)
            {
                return;
            }

            var factor = scrollY > 0f ? ZoomStepFactor : 1f / ZoomStepFactor;
            viewport = GetViewport().Zoomed(pointerPosition, factor);
            Refresh();
        }

        // 押している間のポインタの動きを、パネルの外へ出ても受けるため、ポインタを捕まえる
        private void OnPanPerformed(InputAction.CallbackContext context)
        {
            if (!overlay.IsOpen || !isPointerInside || isPanning || activePointerId >= 0)
            {
                return;
            }
            isPanning = true;
            canvas.CapturePointer(PointerId.mousePointerId);
        }

        private void OnPanCanceled(InputAction.CallbackContext context)
        {
            EndPan();
        }

        private void EndPan()
        {
            if (!isPanning)
            {
                return;
            }
            // ReleasePointer が出す PointerCaptureOutEvent で、終了処理が 2 回走らないようにする
            isPanning = false;
            if (canvas.HasPointerCapture(PointerId.mousePointerId))
            {
                canvas.ReleasePointer(PointerId.mousePointerId);
            }
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            var curve = curveProperty.Value;
            if (activePointerId >= 0 || evt.button != 0 || isPanning || curve == null || curve.length < CurveKeyEditing.MinKeyCount)
            {
                return;
            }

            var currentViewport = GetViewport();
            var position = (Vector2)evt.localPosition;
            // 選択中のキーのハンドルの近くに別のキーがあるとき、ハンドルが先に当たると、そのキーを選べないので、近いほうを選ぶ
            var keyIndex = FindKey(curve, currentViewport, position, out var keyDistance);
            var isHandleHit = TryFindHandle(curve, currentViewport, position, out var side, out var handleDistance);
            if (isHandleHit && (keyIndex < 0 || handleDistance <= keyDistance))
            {
                draggedHandle = side;
                grabOffset = GetHandlePosition(curve[selectedIndex], currentViewport, side) - position;
                BeginDrag(evt);
                return;
            }

            if (keyIndex >= 0)
            {
                // 1 回目に選んだキーと同じキーのときだけ、ダブルクリックと見なす。
                // 近くのキーを続けて押したとき、押した覚えのないキーが消えないようにする。
                // 消せないときは、消えないのに、選択を外して同じ内容を通知しないよう、ふつうのクリックと同じに扱う
                var isDoubleClickOnSelectedKey = evt.clickCount == DoubleClickCount && keyIndex == selectedIndex;
                if (isDoubleClickOnSelectedKey && CurveKeyEditing.CanRemoveKey(curve))
                {
                    selectedIndex = -1;
                    curveProperty.Value = CurveKeyEditing.RemoveKey(curve, keyIndex);
                    return;
                }
                selectedIndex = keyIndex;
                isDraggingKey = true;
                grabOffset = currentViewport.ToPosition(curve[keyIndex].time, curve[keyIndex].value) - position;
                BeginDrag(evt);
                return;
            }

            // キーを押した直後の空き地は、ダブルクリックではない。空き地の 1 回目は、選択を外すので、本当のダブルクリックなら、ここで選択は外れている
            if (evt.clickCount == DoubleClickCount && selectedIndex < 0)
            {
                var clicked = currentViewport.ToTimeValue(position);
                var added = CurveKeyEditing.AddKey(curve, clicked.x, clicked.y, out var addedIndex);
                if (addedIndex >= 0)
                {
                    selectedIndex = addedIndex;
                    curveProperty.Value = added;
                }
                return;
            }
            selectedIndex = -1;
            Refresh();
        }

        private void BeginDrag(PointerDownEvent evt)
        {
            activePointerId = evt.pointerId;
            canvas.CapturePointer(activePointerId);
            evt.StopPropagation();
            Refresh();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            var position = (Vector2)evt.localPosition;
            // PointerEnterEvent は、新しく入ったときにしか来ないので、ポインタが静止したまま開き直したあとは、動いたときに、中にいると分かる
            isPointerInside = canvas.worldBound.Contains(evt.position);
            if (isPanning)
            {
                viewport = GetViewport().Panned(position - pointerPosition);
                Refresh();
            }
            pointerPosition = position;

            if (evt.pointerId != activePointerId)
            {
                return;
            }

            // ドラッグの最中に、外から Value が差し替わると、つかんでいたキーがなくなることがある
            var curve = curveProperty.Value;
            var isSelectionValid = curve != null && curve.length >= CurveKeyEditing.MinKeyCount && selectedIndex >= 0 && selectedIndex < curve.length;
            if (!isSelectionValid)
            {
                EndDrag();
                return;
            }

            var currentViewport = GetViewport();
            var grabbedPosition = position + grabOffset;
            if (isDraggingKey)
            {
                var timeValue = currentViewport.ToTimeValue(grabbedPosition);
                curveProperty.Value = CurveKeyEditing.MoveKey(curve, selectedIndex, timeValue.x, timeValue.y, out selectedIndex);
                return;
            }

            if (draggedHandle is { } side)
            {
                var key = curve[selectedIndex];
                var offset = grabbedPosition - currentViewport.ToPosition(key.time, key.value);
                offset.x = side == CurveTangentSide.In
                    ? Mathf.Min(offset.x, -MinHandleOffsetX)
                    : Mathf.Max(offset.x, MinHandleOffsetX);
                // 普段は前後をなめらかにつなぎ、Alt を押している間だけ、片側だけ動かす
                curveProperty.Value = CurveKeyEditing.SetTangent(
                    curve, selectedIndex, side, currentViewport.ToSlope(offset), !evt.altKey);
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

        // 他の要素にキャプチャを奪われたときも、操作を終える
        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == activePointerId)
            {
                EndDrag();
            }
            if (evt.pointerId == PointerId.mousePointerId)
            {
                isPanning = false;
            }
        }

        private void EndDrag()
        {
            // ReleasePointer が出す PointerCaptureOutEvent で、終了処理が 2 回走らないようにする
            var releasedPointerId = activePointerId;
            activePointerId = -1;
            isDraggingKey = false;
            draggedHandle = null;
            if (canvas.HasPointerCapture(releasedPointerId))
            {
                canvas.ReleasePointer(releasedPointerId);
            }
            Refresh();
        }

        private int FindKey(AnimationCurve curve, CurveViewport currentViewport, Vector2 position, out float distance)
        {
            var nearestIndex = -1;
            var nearestDistance = KeyHitRadius;
            for (var i = 0; i < curve.length; i++)
            {
                var keyDistance = Vector2.Distance(position, currentViewport.ToPosition(curve[i].time, curve[i].value));
                if (keyDistance <= nearestDistance)
                {
                    nearestIndex = i;
                    nearestDistance = keyDistance;
                }
            }
            distance = nearestDistance;
            return nearestIndex;
        }

        // ハンドルを出しているのは、選んだキーだけ
        private bool TryFindHandle(
            AnimationCurve curve, CurveViewport currentViewport, Vector2 position, out CurveTangentSide side, out float distance)
        {
            side = CurveTangentSide.In;
            distance = float.MaxValue;
            if (selectedIndex < 0)
            {
                return false;
            }

            var key = curve[selectedIndex];
            var inDistance = Vector2.Distance(position, GetHandlePosition(key, currentViewport, CurveTangentSide.In));
            var outDistance = Vector2.Distance(position, GetHandlePosition(key, currentViewport, CurveTangentSide.Out));
            distance = Mathf.Min(inDistance, outDistance);
            // 距離が NaN のときも、当たりにしないよう、当たる条件を肯定形で書く
            var isHit = distance <= HandleHitRadius;
            if (!isHit)
            {
                return false;
            }
            side = inDistance <= outDistance ? CurveTangentSide.In : CurveTangentSide.Out;
            return true;
        }

        private static Vector2 GetHandlePosition(Keyframe key, CurveViewport currentViewport, CurveTangentSide side)
        {
            var keyPosition = currentViewport.ToPosition(key.time, key.value);
            if (side == CurveTangentSide.In)
            {
                return keyPosition - currentViewport.ToHandleOffset(key.inTangent, HandleLength);
            }
            return keyPosition + currentViewport.ToHandleOffset(key.outTangent, HandleLength);
        }

        private void Draw(MeshGenerationContext context)
        {
            var curve = curveProperty.Value;
            var area = canvas.contentRect;
            if (curve == null || curve.length < CurveKeyEditing.MinKeyCount || area.width <= Padding.x * 2f || area.height <= Padding.y * 2f)
            {
                return;
            }

            var currentViewport = GetViewport();
            var painter = context.painter2D;
            CurvePainter.Draw(painter, curve, currentViewport, isGridVisible: true);
            for (var i = 0; i < curve.length; i++)
            {
                var isSelected = i == selectedIndex;
                if (isSelected)
                {
                    DrawHandles(painter, curve[i], currentViewport);
                }
                var keyPosition = currentViewport.ToPosition(curve[i].time, curve[i].value);
                FillCircle(painter, keyPosition, KeyRadius, isSelected ? SelectedKeyColor : KeyColor);
            }
        }

        private static void DrawHandles(Painter2D painter, Keyframe key, CurveViewport currentViewport)
        {
            var keyPosition = currentViewport.ToPosition(key.time, key.value);
            var inPosition = GetHandlePosition(key, currentViewport, CurveTangentSide.In);
            var outPosition = GetHandlePosition(key, currentViewport, CurveTangentSide.Out);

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
