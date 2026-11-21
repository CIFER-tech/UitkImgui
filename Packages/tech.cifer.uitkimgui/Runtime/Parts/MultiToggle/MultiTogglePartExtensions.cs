using System.Collections.Generic;

namespace UitkImgui
{
    public static class MultiTogglePartExtensions
    {
        public static MultiTogglePart AddMultiToggle(
            this IPartContainer container, Bindable<string> label, Bindable<IReadOnlyList<string>> names)
        {
            return container.Add(new MultiTogglePart(label, names));
        }
    }
}
