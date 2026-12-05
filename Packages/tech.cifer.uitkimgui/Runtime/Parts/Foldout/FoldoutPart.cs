using System;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class FoldoutPart : UIPart, IPartContainer
    {
        private const string ExpandedArrow = "v";
        private const string CollapsedArrow = ">";

        private readonly VisualElement content;

        public UiValue<bool> IsExpanded { get; }

        internal FoldoutPart(Bindable<string> label, bool isExpanded) : base("Foldout", label)
        {
            content = Root.Q("content");
            IsExpanded = new UiValue<bool>(isExpanded);
            Disposables.Add(IsExpanded);

            var arrow = Root.Q<Label>("arrow");
            Disposables.Add(IsExpanded.Subscribe(isOpen =>
            {
                arrow.text = isOpen ? ExpandedArrow : CollapsedArrow;
                content.style.display = isOpen ? DisplayStyle.Flex : DisplayStyle.None;
            }));
            Root.Q("header").RegisterCallback<ClickEvent>(_ => IsExpanded.Value = !IsExpanded.Value);
        }

        public TPart Add<TPart>(TPart part) where TPart : UIPart
        {
            if (Disposables.IsDisposed)
            {
                part.DisposeIfUnplaced();
                throw new ObjectDisposedException(nameof(FoldoutPart));
            }

            // 元の置き場所の一覧に残ったまま移すと、元の置き場所を破棄したとき、移したパーツも破棄される
            if (part.IsPlaced)
            {
                throw new InvalidOperationException("パーツは、すでに置かれている");
            }

            content.Add(part.Root);
            Disposables.Add(part);
            return part;
        }
    }
}
