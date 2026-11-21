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
        private const float FirstWindowLeft = 220f;
        private const float FirstWindowTop = 16f;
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
        public string Key => MakeKey(GenreName, WindowName);
        public ReactiveProperty<bool> IsVisible { get; } = new(true);
        public Observable<Unit> BoundsChanged => boundsChangedSubject;
        public Rect Bounds => new(position, size);

        internal VisualElement Root { get; }
        internal VisualElement Content { get; }

        internal UIWindow(string genreName, string windowName, int index)
        {
            GenreName = genreName;
            WindowName = windowName;
            position = new Vector2(FirstWindowLeft, FirstWindowTop) + Vector2.one * (CascadeOffset * index);

            Root = PackageResources.InstantiateElement("Window/Window", "window");
            Content = Root.Q<ScrollView>("content").contentContainer;
            var titleLabel = Root.Q<Label>("title");
            titleLabel.text = windowName;

            Root.Q<Button>("close").clicked += Close;
            Root.RegisterCallback<PointerDownEvent>(_ => Root.BringToFront(), TrickleDown.TrickleDown);
            Root.RegisterCallback<GeometryChangedEvent>(_ => ClampToLayer());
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

        // 保存した位置が、解像度の変更などで画面の外に出たときに、つかめる位置へ戻す
        internal void ClampToLayer()
        {
            var previousPosition = position;
            ClampPosition();
            if (position == previousPosition)
            {
                return;
            }
            ApplyBounds();
            // 戻した位置を保存し、次の起動でも同じ補正をしなくて済むようにする
            NotifyBoundsChanged();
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
            position += delta;
            ClampPosition();
            ApplyBounds();
        }

        private void Resize(Vector2 delta)
        {
            size = Vector2.Max(size + delta, new Vector2(MinWidth, MinHeight));
            ApplyBounds();
        }

        private void ClampPosition()
        {
            var layerSize = Root.parent?.layout.size ?? Vector2.zero;
            if (layerSize == Vector2.zero)
            {
                return;
            }
            position.x = Mathf.Clamp(position.x, GrabMargin - size.x, layerSize.x - GrabMargin);
            position.y = Mathf.Clamp(position.y, 0f, layerSize.y - GrabMargin);
        }

        private void ApplyBounds()
        {
            Root.style.left = position.x;
            Root.style.top = position.y;
            Root.style.width = size.x;
            Root.style.height = size.y;
        }
    }
}
