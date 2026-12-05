using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class ImagePart : ValuePart<Texture, string>
    {
        internal ImagePart(Bindable<string> label, Texture initialTexture) : base("Image", label, initialTexture)
        {
            var image = Root.Q<Image>("input");
            Disposables.Add(Value.Subscribe(texture => image.image = texture));
            BindCurrent(() => Value.Value != null ? Value.Value.name : string.Empty);
            RefreshCurrentOn(Value);
        }
    }
}
