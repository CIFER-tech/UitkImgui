using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class ImagePart : ValuePart<Texture, string>
    {
        internal ImagePart(Bindable<string> label, Texture initialTexture) : base("Image", label, initialTexture)
        {
            var image = Root.Q<Image>("input");
            Value.Subscribe(texture => image.image = texture).AddTo(Disposables);
            BindCurrent(Value.Select(texture => texture != null ? texture.name : string.Empty));
        }
    }
}
