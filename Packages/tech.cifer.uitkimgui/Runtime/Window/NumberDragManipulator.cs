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
        // 浮動小数点の誤差で、0.3 が 0.30000001 のように見えないよう、丸める桁数
        private const int FloatDecimals = 4;

        private readonly Func<double> readValue;
        private readonly Action<double> addDelta;
        private readonly bool isInteger;
        private readonly double fixedSensitivity;
        private double pendingDelta;
        private int activePointerId = -1;
        private bool isFine;
        private bool isDragging;
        private float startX;
        private float lastX;

        // fixedSensitivity が 0 より大きいときは、値によらず、1px あたりその量だけ変える
        internal NumberDragManipulator(Func<double> readValue, Action<double> addDelta, bool isInteger, double fixedSensitivity = 0d)
        {
            this.readValue = readValue;
            this.addDelta = addDelta;
            this.isInteger = isInteger;
            this.fixedSensitivity = fixedSensitivity;
        }

        internal static NumberDragManipulator ForFloat(FloatField field)
        {
            return new NumberDragManipulator(
                () => field.value, delta => field.value = (float)Math.Round(field.value + delta, FloatDecimals), false);
        }

        internal static NumberDragManipulator ForInt(IntegerField field)
        {
            // int の範囲を超えると、反対側の端へ回り込むので、long で足してから収める
            return new NumberDragManipulator(
                () => field.value,
                delta => field.value = (int)Math.Clamp(field.value + (long)delta, int.MinValue, int.MaxValue),
                true);
        }

        // 0 から 1 の範囲を、200px ほどで動かせる細かさにし、範囲の外へ出さない
        internal static NumberDragManipulator ForUnitRange(FloatField field)
        {
            return new NumberDragManipulator(
                () => field.value,
                delta => field.value = (float)Math.Round(Mathf.Clamp01(field.value + (float)delta), FloatDecimals),
                false,
                fixedSensitivity: 0.005d);
        }

        // 値が大きいほど、1px あたりの変化量を大きくする (Unity の数値欄と同じ考え方)
        internal static double Sensitivity(double value)
        {
            return Math.Max(1d, Math.Sqrt(Math.Abs(value))) * BaseSensitivity;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            // 内側の入力欄は、押下の伝播を止めるので、トリクルダウンの段階で受ける
            target.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerCancelEvent>(OnPointerCancel, TrickleDown.TrickleDown);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            // ドラッグ中に窓が閉じたりパーツが破棄されたりしても、捕捉を残さない
            if (activePointerId >= 0)
            {
                EndTracking(activePointerId);
            }
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerCancelEvent>(OnPointerCancel, TrickleDown.TrickleDown);
        }

        internal void DragBy(float pixels, bool isFineDrag)
        {
            var sensitivity = fixedSensitivity > 0d ? fixedSensitivity : Sensitivity(readValue());
            var delta = pixels * sensitivity * (isFineDrag ? FineScale : 1d);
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

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != LeftButton && evt.button != RightButton)
            {
                return;
            }
            // 入力中の欄では、文字の選択などを、入力欄に任せる
            if (IsFocusedWithin())
            {
                return;
            }

            // 前の操作の状態が残っていても、新しい押下で、最初からやり直す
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
            // 離したあとのイベントが届かなかったときに、ボタンを押していないのに、値が動き続けないようにする
            if ((evt.pressedButtons & (1 << (isFine ? RightButton : LeftButton))) == 0)
            {
                EndTracking(evt.pointerId);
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
            EndTracking(evt.pointerId);
            if (wasDragging)
            {
                evt.StopPropagation();
            }
        }

        private void OnPointerCancel(PointerCancelEvent evt)
        {
            if (evt.pointerId == activePointerId)
            {
                EndTracking(evt.pointerId);
            }
        }

        private bool IsFocusedWithin()
        {
            var focused = target.panel?.focusController?.focusedElement as VisualElement;
            return focused != null && (focused == target || target.Contains(focused));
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

        // ドラッグ中の Blur などで、状態より先に捕捉が外れることがあるので、捕捉を持っているかで解放する
        private void EndTracking(int pointerId)
        {
            activePointerId = -1;
            isDragging = false;
            if (target.HasPointerCapture(pointerId))
            {
                target.ReleasePointer(pointerId);
            }
        }
    }
}
