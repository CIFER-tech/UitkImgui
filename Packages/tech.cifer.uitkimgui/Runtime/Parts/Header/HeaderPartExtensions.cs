namespace UitkImgui
{
    public static class HeaderPartExtensions
    {
        public static HeaderPart AddHeader(this IPartContainer container, Bindable<string> text)
        {
            return container.Place(new HeaderPart(text));
        }
    }
}
