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
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (activePointerId >= 0 || evt.button != 0)
            {
                return;
            }
            activePointerId = evt.pointerId;
            lastPosition = evt.position;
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
            onDragDelta(position - lastPosition);
            lastPosition = position;
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId != activePointerId)
            {
                return;
            }
            target.ReleasePointer(activePointerId);
            activePointerId = -1;
            onDragEnd();
        }
    }
}
