namespace UitkImgui
{
    public static class SeparatorPartExtensions
    {
        public static SeparatorPart AddSeparator(this IPartContainer container)
        {
            return container.Add(new SeparatorPart());
        }
    }
}
