using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class UIWindow : IPartContainer, IDisposable
    {
        private readonly EventListeners<Action> boundsChangedListeners = new();

        private const float DefaultWidth = 280f;
        private const float DefaultHeight = 240f;
        private const float MinWidth = 120f;
        private const float MinHeight = 60f;
        private const float CascadeOffset = 24f;
        // 違う名前の窓を作り続けても、画面の外へずれていかないよう、この数で元の位置に戻る
        private const int CascadeStepCount = 10;
        // 窓の層は帯の内側から始まるので、左の窓名の一覧 (帯の右の 96px) を避ける
        private const float FirstWindowLeft = 104f;
        private const float FirstWindowTop = 8f;
        // 画面端に寄せたとき、つかんで戻せるように残すタイトルバーの大きさ
        private const float GrabMargin = 48f;
        // 名前に使われない文字にして、("a/b", "c") と ("a", "b/c") を区別する
        private const char KeySeparator = '\u001f';

        private readonly List<UIPart> parts = new();
        private readonly List<UIWindow> children = new();
        private readonly IDisposable scrollSizeSubscription;
        // 子窓のとき、親。親の右上を原点にして、位置を決める
        private readonly UIWindow parent;
        // 子窓のとき、親の右上からのずれ。親のない窓では、画面上の位置
        private Vector2 position;
        private Vector2 size;
        private bool isDisposed;
        private bool hasDecidedVisibility;
        private AnchoredOverlay openOverlay;

        public string GenreName { get; }
        public string WindowName { get; }
        public string Key { get; }
        public UiValue<bool> IsVisible { get; } = new(true);
        // false のとき、右下のつまみを隠し、ドラッグで大きさを変えられなくする。SetBounds や SetDefaults での指定は妨げない
        public UiValue<bool> IsResizable { get; } = new(true);

        public event Action BoundsChanged
        {
            add => boundsChangedListeners.Add(value);
            remove => boundsChangedListeners.Remove(value);
        }

        // 子窓のとき、位置は親の右上からのずれ
        public Rect Bounds => new(position, size);

        internal bool IsApplyingDefaultVisibility { get; private set; }

        // Disposed の通知は破棄の最後なので、破棄の途中かどうかは、これで調べる
        internal bool IsDisposed => isDisposed;

        private bool IsShown => IsVisible.Value && (parent == null || parent.IsShown);

        internal VisualElement Root { get; }
        internal VisualElement Content { get; }

        internal event Action<UIWindow> Disposed;

        internal UIWindow(string genreName, string windowName, int index)
            : this(genreName, windowName, MakeKey(genreName, windowName), null,
                new Vector2(FirstWindowLeft, FirstWindowTop) + Vector2.one * (CascadeOffset * (index % CascadeStepCount)),
                new Vector2(DefaultWidth, DefaultHeight))
        {
        }

        private UIWindow(UIWindow parent, string windowName, Vector2 childSize, Vector2 offset)
            : this(parent.GenreName, windowName, MakeKey(parent.Key, windowName), parent, offset, childSize)
        {
        }

        private UIWindow(string genreName, string windowName, string key, UIWindow parent, Vector2 initialPosition, Vector2 initialSize)
        {
            GenreName = genreName;
            WindowName = windowName;
            Key = key;
            this.parent = parent;
            position = initialPosition;
            size = Vector2.Max(initialSize, new Vector2(MinWidth, MinHeight));

            Root = PackageResources.InstantiateElement("Window/Window", "window");
            Root.userData = this;
            var contentScroll = Root.Q<ScrollView>("content");
            Content = contentScroll.contentContainer;
            Content.AddToClassList("uitkimgui-window__body");
            contentScroll.verticalScroller.AddToClassList("uitkimgui-window__scroller");
            ScrollerKnob.KeepVisible(contentScroll);
            scrollSizeSubscription = UI.MouseWheelScrollSize.Subscribe(scrollSize => contentScroll.mouseWheelScrollSize = scrollSize);
            var titleLabel = Root.Q<Label>("title");
            titleLabel.text = windowName;

            var closeButton = Root.Q<Button>("close");
            closeButton.clicked += Close;
            if (parent != null)
            {
                // 子窓は、親と一緒に出し入れするので、自分では閉じさせない
                closeButton.style.display = DisplayStyle.None;
            }
            Root.RegisterCallback<PointerDownEvent>(_ => BringToFrontOnPress(), TrickleDown.TrickleDown);
            Root.RegisterCallback<GeometryChangedEvent>(_ => ApplyBounds());
            titleLabel.AddManipulator(new PointerDragManipulator(Move, EndMove));
            var resizeHandle = Root.Q("resize-handle");
            resizeHandle.AddManipulator(new PointerDragManipulator(Resize, NotifyBoundsChanged));
            IsResizable.Subscribe(isResizable => resizeHandle.style.display = isResizable ? DisplayStyle.Flex : DisplayStyle.None);

            IsVisible.Subscribe(_ => UpdateDisplay());
            IsVisible.Changed += _ => hasDecidedVisibility = true;
            ApplyBounds();
        }

        public void SetBounds(Rect bounds)
        {
            position = bounds.position;
            size = new Vector2(Mathf.Max(bounds.width, MinWidth), Mathf.Max(bounds.height, MinHeight));
            ApplyBounds();
            NotifyBoundsChanged();
        }

        // 窓を作った直後、保存した状態を戻す前に呼ぶ。保存した位置と大きさ、開閉があれば、あとから上書きされる
        internal void SetDefaults(Vector2 defaultSize, bool isVisible)
        {
            size = Vector2.Max(defaultSize, new Vector2(MinWidth, MinHeight));
            IsVisible.Value = isVisible;
            hasDecidedVisibility = false;
            ApplyBounds();
        }

        // 作成後に開閉を決めるとき、前回の状態や、ユーザの開閉を上書きしないために使う
        public void SetDefaultVisible(bool isVisible)
        {
            if (hasDecidedVisibility)
            {
                return;
            }
            // 既定値まで保存すると、窓に触っていないユーザに、あとで変えた既定値が反映されない
            IsApplyingDefaultVisibility = true;
            IsVisible.Value = isVisible;
            IsApplyingDefaultVisibility = false;
            // 今の開閉と同じ値を指定したときは、通知が出ない
            hasDecidedVisibility = true;
        }

        internal void RestoreState(Rect bounds, bool isVisible)
        {
            SetBounds(bounds);
            IsVisible.Value = isVisible;
            // 作った直後と同じ値を戻したときは、通知が出ない
            hasDecidedVisibility = true;
        }

        public TPart Add<TPart>(TPart part) where TPart : UIPart
        {
            if (isDisposed)
            {
                // 例外を投げると呼び出し側は作ったばかりの part を受け取れないので、ここで破棄して購読を残さない。
                // どこかに置かれた part は、置き場所の持ち物なので、残す
                if (part.Root.parent == null)
                {
                    part.Dispose();
                }
                throw new ObjectDisposedException(nameof(UIWindow));
            }

            Content.Add(part.Root);
            parts.Add(part);
            return part;
        }

        // 親の右上を原点にした窓を足す。親が動くと付いて動き、親が隠れると隠れる。
        // 左の帯の一覧には出さず、位置と大きさは保存しない。親の窓が窓の層に置かれたあとで呼ぶ
        public UIWindow AddChildWindow(string windowName, Vector2 childSize, Vector2 offset = default)
        {
            // 破棄済みの親に足すと、画面に出ず、破棄もされない子窓が残る
            if (isDisposed)
            {
                throw new ObjectDisposedException(nameof(UIWindow));
            }

            foreach (var existing in children)
            {
                if (existing.WindowName == windowName && !existing.IsDisposed)
                {
                    return existing;
                }
            }

            var child = new UIWindow(this, windowName, childSize, offset);
            child.Disposed += OnChildDisposed;
            Root.parent?.Add(child.Root);
            children.Add(child);
            var overlayWindow = TopWindow().FindOverlayWindow();
            if (overlayWindow == null)
            {
                // 層の末尾のままだと、親より前の窓にかぶさる
                ArrangeChildren();
            }
            else if (child.Root.parent != null)
            {
                // 開いている重なりを隠さないよう、その板のすぐ後ろに置く
                child.Root.PlaceBehind(overlayWindow.BackmostElement());
            }
            child.ApplyBounds();
            child.UpdateDisplay();
            return child;
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }
            isDisposed = true;

            foreach (var child in children.ToArray())
            {
                child.Dispose();
            }
            children.Clear();
            foreach (var part in parts)
            {
                part.Dispose();
            }
            parts.Clear();
            scrollSizeSubscription.Dispose();
            IsVisible.Dispose();
            IsResizable.Dispose();
            boundsChangedListeners.Clear();
            Root.RemoveFromHierarchy();
            Disposed?.Invoke(this);
        }

        internal static string MakeKey(string genreName, string windowName)
        {
            return genreName + KeySeparator + windowName;
        }

        // 親子の窓は同じ層の兄弟要素なので、まとめて前へ出さないと、一部が他の窓の下に残る
        internal void BringToFront()
        {
            var window = this;
            // children の順が重なりの順なので、最上位の窓から自分までの経路を、それぞれ末尾へ移す
            while (window.parent != null)
            {
                window.parent.children.Remove(window);
                window.parent.children.Add(window);
                window = window.parent;
            }
            window.Root.BringToFront();
            window.ArrangeChildren();
        }

        // 重なりを開いている間に押せるのは、重なりと基準の要素だけ。並べ直すと、重なりの下に敷いた板が、窓の直下から外れる
        internal void BringToFrontOnPress()
        {
            if (TopWindow().FindOverlayWindow() != null)
            {
                return;
            }
            BringToFront();
        }

        // 自分は動かさずに、子窓を自分のすぐ前へ並べる。開いている重なりは窓の中にあるので、その間は、子窓を後ろへ置く。
        // 戻り値は、並べたうちで一番前の要素
        private VisualElement ArrangeChildren()
        {
            var front = Root;
            if (Root.parent == null)
            {
                return front;
            }

            foreach (var child in children)
            {
                if (openOverlay != null)
                {
                    child.Root.PlaceBehind(BackmostElement());
                    child.ArrangeChildren();
                }
                else
                {
                    child.Root.PlaceInFront(front);
                    front = child.ArrangeChildren();
                }
            }
            return front;
        }

        // 自分と、自分の直下に敷いた重なりの板のうち、いちばん後ろの要素。ほかの窓は、これより後ろに置いて、板を窓の直下に保つ
        private VisualElement BackmostElement()
        {
            var layer = Root.parent;
            var index = layer.IndexOf(Root);
            while (index > 0 && layer[index - 1].ClassListContains(AnchoredOverlay.BackdropClass))
            {
                index--;
            }
            return layer[index];
        }

        internal void OnOverlayOpened(AnchoredOverlay overlay)
        {
            // 親子の窓で 2 つ開くと、片方が板から離れて崩れる。ポインタでは先に閉じるので、キー操作でもそろえる
            TopWindow().CloseOverlays();
            openOverlay = overlay;
            BringToFront();
        }

        internal void OnOverlayClosed()
        {
            openOverlay = null;
            TopWindow().ArrangeChildren();
        }

        private UIWindow TopWindow()
        {
            return parent == null ? this : parent.TopWindow();
        }

        private void CloseOverlays()
        {
            openOverlay?.Close();
            foreach (var child in children)
            {
                child.CloseOverlays();
            }
        }

        private UIWindow FindOverlayWindow()
        {
            if (openOverlay != null)
            {
                return this;
            }
            foreach (var child in children)
            {
                var found = child.FindOverlayWindow();
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        private void OnChildDisposed(UIWindow child)
        {
            children.Remove(child);
        }

        private void NotifyBoundsChanged()
        {
            boundsChangedListeners.Raise();
        }

        private void Close()
        {
            IsVisible.Value = false;
        }

        private void UpdateDisplay()
        {
            Root.style.display = IsShown ? DisplayStyle.Flex : DisplayStyle.None;
            if (!IsShown)
            {
                // 重なりの板は窓の外にあるので、閉じないと、見えないまま残ってクリックを遮る
                openOverlay?.Close();
            }
            foreach (var child in children)
            {
                child.UpdateDisplay();
            }
        }

        private Vector2 PositionOrigin()
        {
            return parent == null ? Vector2.zero : parent.ShownPosition() + new Vector2(parent.size.x, 0f);
        }

        private Vector2 ShownPosition()
        {
            return ClampedPosition(PositionOrigin() + position);
        }

        internal void Move(Vector2 delta)
        {
            // 子の位置は親からの相対なので、最上位の窓を動かせば、親も子も孫もまとめて動く
            if (parent != null)
            {
                parent.Move(delta);
                return;
            }

            var origin = PositionOrigin();
            var moved = ClampedPosition(ClampedPosition(origin + position) + delta);
            position = moved - origin;
            ApplyBounds();
        }

        // Move で動くのは最上位の窓なので、位置を保存させるのも、その窓
        internal void EndMove()
        {
            TopWindow().NotifyBoundsChanged();
        }

        internal void Resize(Vector2 delta)
        {
            if (!IsResizable.Value)
            {
                return;
            }

            size = Vector2.Max(size + delta, new Vector2(MinWidth, MinHeight));
            ApplyBounds();
        }

        private Vector2 ClampedPosition(Vector2 value)
        {
            var layerSize = Root.parent?.layout.size ?? Vector2.zero;
            if (layerSize == Vector2.zero)
            {
                return value;
            }

            // 画面が GrabMargin より小さくても、範囲が逆にならないようにする
            var minX = GrabMargin - size.x;
            var maxY = Mathf.Max(0f, layerSize.y - GrabMargin);
            return new Vector2(
                Mathf.Clamp(value.x, minX, Mathf.Max(minX, layerSize.x - GrabMargin)),
                Mathf.Clamp(value.y, 0f, maxY));
        }

        // 画面が小さくなっても、保存する位置は変えず、表示だけをつかめる位置へ収める。
        // 一時的な縮小で、保存した位置を上書きしないため
        internal void ApplyBounds()
        {
            var shownPosition = ShownPosition();
            Root.style.left = shownPosition.x;
            Root.style.top = shownPosition.y;
            Root.style.width = size.x;
            Root.style.height = size.y;
            foreach (var child in children)
            {
                child.ApplyBounds();
            }
        }
    }
}
