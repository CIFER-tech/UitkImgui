using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    // 数値の欄を、左右へドラッグして増減する。左ボタンは通常、右ボタンは 1/10 の量。
    // 動かさずに離したときは、これまでどおり、クリックして文字を入力できる
    internal sealed class NumberDragManipulator : PointerManipulator
    {
        private const float DragThresholdPixels = 3f;
        private const double FineScale = 0.1d;
        private const double BaseSensitivity = 0.03d;
        private const int LeftButton = 0;
        private const int RightButton = 1;

        private readonly Func<double> readValue;
        private readonly Action<double> addDelta;
        private readonly bool isInteger;
        private double pendingDelta;
        private int activePointerId = -1;
        private bool isFine;
        private bool isDragging;
        private float startX;
        private float lastX;

        internal NumberDragManipulator(Func<double> readValue, Action<double> addDelta, bool isInteger)
        {
            this.readValue = readValue;
            this.addDelta = addDelta;
            this.isInteger = isInteger;
        }

        internal static NumberDragManipulator ForFloat(FloatField field)
        {
            return new NumberDragManipulator(() => field.value, delta => field.value += (float)delta, false);
        }

        internal static NumberDragManipulator ForInt(IntegerField field)
        {
            return new NumberDragManipulator(() => field.value, delta => field.value += (int)delta, true);
        }

        // 値が大きいほど、1px あたりの変化量を大きくする (Unity の数値欄と同じ考え方)
        internal static double Sensitivity(double value)
        {
            return Math.Max(1d, Math.Sqrt(Math.Abs(value))) * BaseSensitivity;
        }

        internal void DragBy(float pixels, bool isFineDrag)
        {
            var delta = pixels * Sensitivity(readValue()) * (isFineDrag ? FineScale : 1d);
            if (!isInteger)
            {
                addDelta(delta);
                return;
            }

            // 整数は、1 に満たない端数をためて、届いたぶんだけ増減する
            pendingDelta += delta;
            var wholeDelta = Math.Truncate(pendingDelta);
            if (wholeDelta != 0d)
            {
                pendingDelta -= wholeDelta;
                addDelta(wholeDelta);
            }
        }

        protected override void RegisterCallbacksOnTarget()
        {
            // 内側の入力欄は、押下の伝播を止めるので、トリクルダウンの段階で受ける
            target.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            // 前の操作の状態が残っていても、新しい押下で、最初からやり直す
            if (evt.button != LeftButton && evt.button != RightButton)
            {
                return;
            }
            activePointerId = evt.pointerId;
            isFine = evt.button == RightButton;
            isDragging = false;
            startX = evt.position.x;
            lastX = startX;
            pendingDelta = 0d;
            // 内側の入力欄も押下でポインタを捕まえ、捕まえている間は、移動が欄まで届かない。その処理が終わったあとで、捕まえ直す
            var pointerId = evt.pointerId;
            target.schedule.Execute(() => CaptureIfStillPressed(pointerId));
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != activePointerId)
            {
                return;
            }

            if (!isDragging)
            {
                if (Mathf.Abs(evt.position.x - startX) < DragThresholdPixels)
                {
                    return;
                }
                BeginDrag();
            }

            DragBy(evt.position.x - lastX, isFine);
            lastX = evt.position.x;
            evt.StopPropagation();
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId != activePointerId)
            {
                return;
            }

            var wasDragging = isDragging;
            activePointerId = -1;
            isDragging = false;
            // ドラッグ中の Blur などで、状態より先に捕捉が外れることがあるので、捕捉を持っているかで解放する
            if (target.HasPointerCapture(evt.pointerId))
            {
                target.ReleasePointer(evt.pointerId);
            }
            if (wasDragging)
            {
                evt.StopPropagation();
            }
        }

        private void CaptureIfStillPressed(int pointerId)
        {
            if (activePointerId == pointerId)
            {
                target.CapturePointer(pointerId);
            }
        }

        private void BeginDrag()
        {
            isDragging = true;
            // 欄に選択範囲やカーソルが残らないようにする
            target.panel?.focusController?.focusedElement?.Blur();
        }
    }
}
