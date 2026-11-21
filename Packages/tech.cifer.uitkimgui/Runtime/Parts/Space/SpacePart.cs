using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class SpacePart : UIPart
    {
        public ReactiveProperty<float> Height { get; }

        internal SpacePart(Bindable<float> height) : base("Space", string.Empty)
        {
            Height = BindProperty(height);
            Height.Subscribe(value => Root.style.height = value).AddTo(Disposables);
        }
    }
}
