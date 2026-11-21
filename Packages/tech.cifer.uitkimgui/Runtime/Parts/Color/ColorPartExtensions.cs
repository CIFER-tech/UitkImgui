using UnityEngine;

namespace UitkImgui
{
    public static class ColorPartExtensions
    {
        public static ColorPart AddColor(this IPartContainer container, Bindable<string> label)
        {
            return container.AddColor(label, Color.white);
        }

        public static ColorPart AddColor(this IPartContainer container, Bindable<string> label, Color initialValue)
        {
            return container.Add(new ColorPart(label, initialValue));
        }
    }
}
