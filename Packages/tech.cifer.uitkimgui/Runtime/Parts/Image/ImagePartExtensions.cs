using UnityEngine;

namespace UitkImgui
{
    public static class ImagePartExtensions
    {
        public static ImagePart AddImage(this IPartContainer container, Bindable<string> label, Texture initialTexture = null)
        {
            return container.Place(new ImagePart(label, initialTexture));
        }
    }
}
