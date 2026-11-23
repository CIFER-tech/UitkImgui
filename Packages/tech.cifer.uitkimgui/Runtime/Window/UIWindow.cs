using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class UIWindow : IPartContainer, IDisposable
    {
        private const float DefaultWidth = 280f;
        private const float DefaultHeight = 240f;
        private const float MinWidth = 120f;
        private const float MinHeight = 60f;
        private const float CascadeOffset = 24f;
        // 窓の層は帯の内側から始まるので、左の窓名の一覧 (帯の右の 96px) を避ける
        private const float FirstWindowLeft = 104f;
        private const float FirstWindowTop = 8f;
        // 画面端に寄せたとき、つかんで戻せるように残すタイトルバーの大きさ
        private const float GrabMargin = 48f;
        // 名前に使われない文字にして、("a/b", "c") と ("a", "b/c") を区別する
        private const char KeySeparator = '\u001f';

        private readonly CompositeDisposable disposables = new();
        private readonly Subject<Unit> boundsChangedSubject = new();
        private readonly List<UIPart> parts = new();
        private Vector2 position;
        private Vector2 size = new(DefaultWidth, DefaultHeight);

        public string GenreName { get; }
        public string WindowName { get; }
        public string Key { get; }
        public ReactiveProperty<bool> IsVisible { get; } = new(true);
        public Observable<Unit> BoundsChanged => boundsChangedSubject;
        public Rect Bounds => new(position, size);

        internal VisualElement Root { get; }
        internal VisualElement Content { get; }

        internal UIWindow(string genreName, string windowName, int index)
        {
            GenreName = genreName;
            WindowName = windowName;
            Key = MakeKey(genreName, windowName);
            position = new Vector2(FirstWindowLeft, FirstWindowTop) + Vector2.one * (CascadeOffset * index);

            Root = PackageResources.InstantiateElement("Window/Window", "window");
            var contentScroll = Root.Q<ScrollView>("content");
            Content = contentScroll.contentContainer;
            Content.AddToClassList("uitkimgui-window__body");
            contentScroll.verticalScroller.AddToClassList("uitkimgui-window__scroller");
            ScrollerKnob.KeepVisible(contentScroll);
            var titleLabel = Root.Q<Label>("title");
            titleLabel.text = windowName;

            Root.Q<Button>("close").clicked += Close;
            Root.RegisterCallback<PointerDownEvent>(_ => Root.BringToFront(), TrickleDown.TrickleDown);
            Root.RegisterCallback<GeometryChangedEvent>(_ => ApplyBounds());
            titleLabel.AddManipulator(new PointerDragManipulator(Move, NotifyBoundsChanged));
            Root.Q("resize-handle").AddManipulator(new PointerDragManipulator(Resize, NotifyBoundsChanged));

            IsVisible.Subscribe(isVisible => Root.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None)
                .AddTo(disposables);
            ApplyBounds();
        }

        public void SetBounds(Rect bounds)
        {
            position = bounds.position;
            size = new Vector2(Mathf.Max(bounds.width, MinWidth), Mathf.Max(bounds.height, MinHeight));
            ApplyBounds();
            NotifyBoundsChanged();
        }

        public TPart Add<TPart>(TPart part) where TPart : UIPart
        {
            Content.Add(part.Root);
            parts.Add(part);
            return part;
        }

        public void Dispose()
        {
            foreach (var part in parts)
            {
                part.Dispose();
            }
            parts.Clear();
            disposables.Dispose();
            IsVisible.Dispose();
            boundsChangedSubject.Dispose();
            Root.RemoveFromHierarchy();
        }

        internal static string MakeKey(string genreName, string windowName)
        {
            return genreName + KeySeparator + windowName;
        }

        private void NotifyBoundsChanged()
        {
            boundsChangedSubject.OnNext(Unit.Default);
        }

        private void Close()
        {
            IsVisible.Value = false;
        }

        private void Move(Vector2 delta)
        {
            position = ClampedPosition(ClampedPosition(position) + delta);
            ApplyBounds();
        }

        private void Resize(Vector2 delta)
        {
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
            var shownPosition = ClampedPosition(position);
            Root.style.left = shownPosition.x;
            Root.style.top = shownPosition.y;
            Root.style.width = size.x;
            Root.style.height = size.y;
        }
    }
}
