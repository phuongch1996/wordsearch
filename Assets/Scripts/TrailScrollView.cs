using UnityEngine;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    internal sealed class TrailScrollView : ScrollView
    {
        private const float DragThreshold = 8f;
        private VisualElement pointerRoot;
        private VisualElement mouseCaptureTarget;
        private bool dragging;
        private float startY, startOffset;

        public TrailScrollView() : base(ScrollViewMode.Vertical)
        {
            horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            verticalScrollerVisibility = ScrollerVisibility.Hidden;

            // ScrollView already handles touch dragging and inertia.
            var viewport = contentViewport;
            viewport.RegisterCallback<PointerDownEvent>(OnMouseDown, TrickleDown.TrickleDown);
            viewport.RegisterCallback<PointerCaptureEvent>(OnMouseCapture);
            viewport.RegisterCallback<PointerCaptureOutEvent>(evt =>
            {
                if (evt.pointerId == PointerId.mousePointerId && evt.target == viewport)
                    EndDrag();
            });
            viewport.RegisterCallback<DetachFromPanelEvent>(_ => EndDrag());
        }

        private void OnMouseCapture(PointerCaptureEvent evt)
        {
            if (evt.pointerId != PointerId.mousePointerId || pointerRoot == null) return;
            SetMouseCaptureTarget(evt.target as VisualElement);
        }

        private void SetMouseCaptureTarget(VisualElement target)
        {
            if (mouseCaptureTarget == target) return;
            // Buttons capture the pointer on press. Captured events can be delivered
            // directly to the button, bypassing the panel's trickle-down listener.
            mouseCaptureTarget?.UnregisterCallback<PointerMoveEvent>(OnMouseMove, TrickleDown.TrickleDown);
            mouseCaptureTarget?.UnregisterCallback<PointerUpEvent>(OnMouseUp, TrickleDown.TrickleDown);
            mouseCaptureTarget = target;
            mouseCaptureTarget?.RegisterCallback<PointerMoveEvent>(OnMouseMove, TrickleDown.TrickleDown);
            mouseCaptureTarget?.RegisterCallback<PointerUpEvent>(OnMouseUp, TrickleDown.TrickleDown);
        }

        private void OnMouseDown(PointerDownEvent evt)
        {
            if (evt.pointerId != PointerId.mousePointerId || evt.button != 0) return;
            EndDrag();
            if (verticalScroller.highValue <= 0) return;

            for (var target = evt.target as VisualElement; target != null && target != contentViewport; target = target.parent)
                if (target is TextField or DropdownField) return;

            startY = evt.position.y;
            startOffset = scrollOffset.y;
            pointerRoot = panel.visualTree;
            pointerRoot.RegisterCallback<PointerMoveEvent>(OnMouseMove, TrickleDown.TrickleDown);
            pointerRoot.RegisterCallback<PointerUpEvent>(OnMouseUp, TrickleDown.TrickleDown);
        }

        private void OnMouseMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != PointerId.mousePointerId) return;
            if ((evt.pressedButtons & 1) == 0)
            {
                EndDrag();
                return;
            }

            float delta = evt.position.y - startY;
            if (!dragging)
            {
                if (Mathf.Abs(delta) < DragThreshold) return;
                dragging = true;
                contentViewport.CapturePointer(evt.pointerId);
            }

            scrollOffset = new Vector2(0, Mathf.Clamp(startOffset - delta, 0, verticalScroller.highValue));
            evt.StopImmediatePropagation();
        }

        private void OnMouseUp(PointerUpEvent evt)
        {
            if (evt.pointerId != PointerId.mousePointerId || evt.button != 0) return;
            if (dragging) evt.StopImmediatePropagation();
            EndDrag();
        }

        private void EndDrag()
        {
            SetMouseCaptureTarget(null);
            if (pointerRoot != null)
            {
                pointerRoot.UnregisterCallback<PointerMoveEvent>(OnMouseMove, TrickleDown.TrickleDown);
                pointerRoot.UnregisterCallback<PointerUpEvent>(OnMouseUp, TrickleDown.TrickleDown);
                pointerRoot = null;
            }
            dragging = false;
            if (contentViewport.HasPointerCapture(PointerId.mousePointerId))
                contentViewport.ReleasePointer(PointerId.mousePointerId);
        }
    }
}
