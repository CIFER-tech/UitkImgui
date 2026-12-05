namespace UitkImgui
{
    public static class TogglePartExtensions
    {
        public static TogglePart AddToggle(this IPartContainer container, Bindable<string> label, bool initialValue = false)
        {
            return container.Place(new TogglePart(label, initialValue));
        }
    }
}
