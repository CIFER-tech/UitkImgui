using System.Collections.Generic;

namespace UitkImgui
{
    public static class MultiDropdownPartExtensions
    {
        public static MultiDropdownPart AddMultiDropdown(
            this IPartContainer container, Bindable<string> label, Bindable<IReadOnlyList<string>> options)
        {
            return container.Place(new MultiDropdownPart(label, options));
        }
    }
}
