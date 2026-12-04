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
            // 上部バーでは横に並ぶので、同じ値が横の余白になるよう、幅にも書く
            Height.Subscribe(value =>
                {
                    Root.style.height = value;
                    Root.style.width = value;
                })
                .AddTo(Disposables);
        }
    }
}
