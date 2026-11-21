using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class FoldoutPart : UIPart, IPartContainer
    {
        private const string ExpandedArrow = "v";
        private const string CollapsedArrow = ">";

        private readonly VisualElement content;

        public ReactiveProperty<bool> Expanded { get; }

        internal FoldoutPart(Bindable<string> label, bool isExpanded) : base("Foldout", label)
        {
            content = Root.Q("content");
            Expanded = new ReactiveProperty<bool>(isExpanded);
            Disposables.Add(Expanded);

            var arrow = Root.Q<Label>("arrow");
            Expanded.Subscribe(isOpen =>
                {
                    arrow.text = isOpen ? ExpandedArrow : CollapsedArrow;
                    content.style.display = isOpen ? DisplayStyle.Flex : DisplayStyle.None;
                })
                .AddTo(Disposables);
            Root.Q("header").RegisterCallback<ClickEvent>(_ => Expanded.Value = !Expanded.Value);
        }

        public TPart Add<TPart>(TPart part) where TPart : UIPart
        {
            content.Add(part.Root);
            Disposables.Add(part);
            return part;
        }
    }
}
