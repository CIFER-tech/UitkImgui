namespace UitkImgui
{
    public static class LabelPartExtensions
    {
        public static LabelPart AddLabel(this IPartContainer container, Bindable<string> text)
        {
            return container.Place(new LabelPart(text));
        }
    }
}
