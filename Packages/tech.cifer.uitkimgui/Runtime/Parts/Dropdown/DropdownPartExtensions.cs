using System.Collections.Generic;

namespace UitkImgui
{
    public static class DropdownPartExtensions
    {
        public static DropdownPart AddDropdown(
            this IPartContainer container, Bindable<string> label, Bindable<IReadOnlyList<string>> options, int initialIndex = 0)
        {
            return container.Place(new DropdownPart(label, options, initialIndex));
        }
    }
}
