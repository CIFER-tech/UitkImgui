using System.Collections.Generic;

namespace UitkImgui
{
    public static class RadioPartExtensions
    {
        public static RadioPart AddRadio(
            this IPartContainer container,
            Bindable<string> label,
            Bindable<IReadOnlyList<string>> names,
            int initialIndex = 0,
            bool isHorizontal = false)
        {
            return container.Add(new RadioPart(label, names, initialIndex, isHorizontal));
        }
    }
}
