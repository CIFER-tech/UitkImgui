using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    // 他のパーツを押し下げず、ScrollView にも切られないよう、窓 (窓の外ならドキュメントのルート) の直下へ移して、基準の要素の下に重ねる
    internal sealed class AnchoredOverlay
    {
        internal const string BackdropClass = "uitkimgui-backdrop";
        internal const string DocumentClass = "uitkimgui-document";
        private const string WindowClass = "uitkimgui-window";
        private const string OutsideWindowClass = "uitkimgui-overlay--outside-window";
        private const long AnchorWatchIntervalMs = 50;

        private readonly VisualElement overlay;
        private readonly VisualElement anchor;
        private readonly VisualElement home;
        private VisualElement panelRoot;
        private VisualElement openedHost;
        private float belowAnchorTop;
        private float anchorTop;
        private float anchorLeft;
        private VisualElement backdrop;
        private IVisualElementScheduledItem anchorWatch;
        private Rect openedAnchorBounds;

        internal bool IsOpen { get; private set; }

        // 中身が、ドラッグなどの途中で閉じられても、隠れた要素の上で、操作を続けないようにするため
        internal event Action Closed;

        // ホイールで中身を拡大縮小する重なりは、重なりの上のホイールで閉じない。
        // 重なりは ScrollView の中ではないので、重なりの上のホイールが、取り残される側を動かすことはない
        internal bool CanStayOpenOnWheelInside { get; set; }

        // home は、閉じたときに overlay を戻す親
        internal AnchoredOverlay(VisualElement overlay, VisualElement anchor, VisualElement home)
        {
            this.overlay = overlay;
            this.anchor = anchor;
            this.home = home;
            overlay.style.display = DisplayStyle.None;
            overlay.RegisterCallback<GeometryChangedEvent>(OnOverlayGeometryChanged);
        }

        internal void Toggle()
        {
            if (IsOpen)
            {
                Close();
                return;
            }
            Open();
        }

        internal void Open()
        {
            var host = FindHost();
            if (host == null)
            {
                return;
            }

            // 窓の外へ広がる重なりが、あとから置かれた別の窓に隠れないよう、窓ごと前へ出す
            var isInWindow = host.ClassListContains(WindowClass);
            if (host.userData is UIWindow window)
            {
                window.OnOverlayOpened(this);
            }
            else if (isInWindow)
            {
                host.BringToFront();
            }
            overlay.EnableInClassList(OutsideWindowClass, !isInWindow);
            var anchorBounds = host.WorldToLocal(anchor.worldBound);
            // 絶対配置の座標は、枠の内側から測るので、枠の太さのぶんを引く
            anchorLeft = anchorBounds.x - host.resolvedStyle.borderLeftWidth;
            overlay.style.left = anchorLeft;
            belowAnchorTop = anchorBounds.yMax - host.resolvedStyle.borderTopWidth;
            anchorTop = anchorBounds.y - host.resolvedStyle.borderTopWidth;
            overlay.style.top = belowAnchorTop;
            openedHost = host;
            // 窓の外 (上の帯) の基準は狭いので、幅は中身に合わせ、下限は USS で決める
            overlay.style.width = isInWindow ? new StyleLength(anchorBounds.width) : new StyleLength(StyleKeyword.Auto);
            overlay.RemoveFromHierarchy();
            host.Add(overlay);
            overlay.style.display = DisplayStyle.Flex;
            IsOpen = true;
            ShowBackdrop(host);

            // 基準の上のパーツの高さが変わると、基準の親の中の位置は同じまま、画面の位置だけが動き、イベントが来ない。
            // 重なりだけが取り残されないよう、開いている間は、基準の画面上の位置を確かめる
            openedAnchorBounds = anchor.worldBound;
            anchorWatch = overlay.schedule.Execute(CloseIfAnchorMoved).Every(AnchorWatchIntervalMs);

            // 窓の外を押したときと、窓をスクロールしたときは、重なりだけが取り残されないよう閉じる
            panelRoot = host.panel?.visualTree;
            panelRoot?.RegisterCallback<PointerDownEvent>(OnPanelInput, TrickleDown.TrickleDown);
            panelRoot?.RegisterCallback<WheelEvent>(OnPanelInput, TrickleDown.TrickleDown);
        }

        internal void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            var closedHost = openedHost;
            openedHost = null;
            anchorWatch?.Pause();
            anchorWatch = null;
            panelRoot?.UnregisterCallback<PointerDownEvent>(OnPanelInput, TrickleDown.TrickleDown);
            panelRoot?.UnregisterCallback<WheelEvent>(OnPanelInput, TrickleDown.TrickleDown);
            panelRoot = null;
            backdrop?.RemoveFromHierarchy();
            backdrop = null;
            overlay.style.display = DisplayStyle.None;
            overlay.RemoveFromHierarchy();
            home.Add(overlay);
            (closedHost.userData as UIWindow)?.OnOverlayClosed();
            Closed?.Invoke();
        }

        // 重なりの高さは、レイアウトのあとにしか分からないので、レイアウトのたびに、同じ計算で置き直す
        private void OnOverlayGeometryChanged(GeometryChangedEvent evt)
        {
            var panel = openedHost?.panel;
            if (!IsOpen || panel == null || float.IsNaN(overlay.layout.height))
            {
                return;
            }

            var panelBounds = openedHost.WorldToLocal(panel.visualTree.worldBound);
            var borderTop = openedHost.resolvedStyle.borderTopWidth;
            var top = PlaceTop(
                belowAnchorTop, anchorTop, overlay.layout.height, panelBounds.yMin - borderTop, panelBounds.yMax - borderTop);
            if (!Mathf.Approximately(overlay.style.top.value.value, top))
            {
                overlay.style.top = top;
            }

            // 窓の中では、窓が画面の端にあっても、基準からずらさない
            if (openedHost.ClassListContains(WindowClass))
            {
                return;
            }
            var borderLeft = openedHost.resolvedStyle.borderLeftWidth;
            var left = PlaceLeft(anchorLeft, overlay.layout.width, panelBounds.xMin - borderLeft, panelBounds.xMax - borderLeft);
            if (!Mathf.Approximately(overlay.style.left.value.value, left))
            {
                overlay.style.left = left;
            }
        }

        // 右へはみ出すときは左へ寄せ、画面より広いときは、左端を合わせる
        internal static float PlaceLeft(float anchorLeft, float width, float minLeft, float maxRight)
        {
            return Mathf.Max(minLeft, Mathf.Min(anchorLeft, maxRight - width));
        }

        // 下に収まるときは、基準の下。収まらず、上に収まるときは、基準を覆わないよう、基準の上。
        // どちらにも収まらないときは、画面の中に収め、画面より高いときは、上端を合わせる
        internal static float PlaceTop(float belowAnchorTop, float anchorTop, float height, float minTop, float maxBottom)
        {
            if (belowAnchorTop + height <= maxBottom)
            {
                return belowAnchorTop;
            }

            var aboveAnchorTop = anchorTop - height;
            if (aboveAnchorTop >= minTop)
            {
                return aboveAnchorTop;
            }

            var maxTop = maxBottom - height;
            if (maxTop < minTop)
            {
                return minTop;
            }
            return Mathf.Clamp(belowAnchorTop, minTop, maxTop);
        }

        // ドキュメントのルートは PickingMode.Ignore で、何もない背景を押しても PointerDown が来ない。
        // 押されるものを敷いて、パネルルートの OnPanelInput まで届かせる
        private void ShowBackdrop(VisualElement host)
        {
            backdrop = new VisualElement { pickingMode = PickingMode.Position };
            backdrop.AddToClassList(BackdropClass);
            // テーマの USS が届かないパネル直下にも敷くので、配置は USS でなくコードで指定する
            backdrop.style.position = Position.Absolute;
            backdrop.style.left = 0;
            backdrop.style.top = 0;
            backdrop.style.right = 0;
            backdrop.style.bottom = 0;

            // 窓がないときは、host がドキュメントのルートや最上位なので、host の中で重ねる要素の直前に敷く
            if (!host.ClassListContains(WindowClass) || host.parent == null)
            {
                host.Insert(host.IndexOf(overlay), backdrop);
                return;
            }
            host.parent.Insert(host.parent.IndexOf(host), backdrop);
        }

        // 窓の外 (上の帯など) にあるパーツでも開けるよう、窓がなければ、ドキュメントのルートへ重ねる。
        // それより上のパネルのルートには、パーツの USS が届かない
        private VisualElement FindHost()
        {
            VisualElement topmost = null;
            for (var ancestor = home.parent; ancestor != null; ancestor = ancestor.parent)
            {
                if (ancestor.ClassListContains(WindowClass) || ancestor.ClassListContains(DocumentClass))
                {
                    return ancestor;
                }
                topmost = ancestor;
            }
            return topmost;
        }

        private void CloseIfAnchorMoved()
        {
            if (anchor.worldBound != openedAnchorBounds)
            {
                Close();
            }
        }

        private void OnPanelInput(EventBase inputEvent)
        {
            var target = inputEvent.target as VisualElement;
            var isInsideOverlay = target == overlay || overlay.Contains(target);
            if (inputEvent is WheelEvent && CanStayOpenOnWheelInside && isInsideOverlay)
            {
                return;
            }

            // ホイールは、基準の上でも ScrollView を動かし、基準だけが動いて重なりが取り残されるので、常に閉じる
            if (inputEvent is PointerDownEvent)
            {
                var isInsideAnchor = target == anchor || anchor.Contains(target);
                // 基準の要素は、自分で開閉するので、ここでは閉じない
                if (isInsideOverlay || isInsideAnchor)
                {
                    return;
                }
            }
            Close();
        }
    }
}
