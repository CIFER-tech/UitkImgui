using System.Collections.Generic;

namespace UitkImgui
{
    public static class SelectButtonsPartExtensions
    {
        public static SelectButtonsPart AddSelectButtons(
            this IPartContainer container, Bindable<string> label, Bindable<IReadOnlyList<string>> names, int initialIndex = 0)
        {
            return container.Place(new SelectButtonsPart(label, names, initialIndex));
        }
    }
}
