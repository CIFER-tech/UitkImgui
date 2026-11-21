using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal sealed class PointerDragManipulator : PointerManipulator
    {
        private readonly Action<Vector2> onDragDelta;
        private readonly Action onDragEnd;
        private int activePointerId = -1;
        private Vector2 lastPosition;
        private bool hasMoved;

        internal PointerDragManipulator(Action<Vector2> onDragDelta, Action onDragEnd)
        {
            this.onDragDelta = onDragDelta;
            this.onDragEnd = onDragEnd;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp);
            target.RegisterCallback<PointerCancelEvent>(OnPointerCancel);
            target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
            target.UnregisterCallback<PointerCancelEvent>(OnPointerCancel);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (activePointerId >= 0 || evt.button != 0)
            {
                return;
            }
            activePointerId = evt.pointerId;
            lastPosition = evt.position;
            hasMoved = false;
            target.CapturePointer(activePointerId);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != activePointerId || !target.HasPointerCapture(activePointerId))
            {
                return;
            }
            var position = (Vector2)evt.position;
            hasMoved = true;
            onDragDelta(position - lastPosition);
            lastPosition = position;
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId != activePointerId || evt.button != 0)
            {
                return;
            }
            // ReleasePointer が出す PointerCaptureOutEvent で、終了処理が 2 回走らないようにする
            var releasedPointerId = activePointerId;
            activePointerId = -1;
            target.ReleasePointer(releasedPointerId);
            NotifyDragEnd();
        }

        private void OnPointerCancel(PointerCancelEvent evt)
        {
            if (evt.pointerId == activePointerId)
            {
                EndDrag();
            }
        }

        // 他の要素にキャプチャを奪われたときも、ドラッグを終えて次の操作を受け付ける
        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == activePointerId)
            {
                EndDrag();
            }
        }

        private void EndDrag()
        {
            activePointerId = -1;
            NotifyDragEnd();
        }

        // 動かさずに離しただけのクリックでは、保存を走らせない
        private void NotifyDragEnd()
        {
            if (hasMoved)
            {
                onDragEnd();
            }
        }
    }
}
