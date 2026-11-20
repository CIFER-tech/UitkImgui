using System.Collections.Generic;

namespace UitkImgui
{
    public static class MultiSelectButtonsPartExtensions
    {
        public static MultiSelectButtonsPart AddMultiSelectButtons(
            this IPartContainer container, Bindable<string> label, Bindable<IReadOnlyList<string>> names)
        {
            return container.Add(new MultiSelectButtonsPart(label, names));
        }
    }
}
