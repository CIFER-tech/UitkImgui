namespace UitkImgui
{
    public static class LogPartExtensions
    {
        private const int DefaultMaxLines = 100;

        public static LogPart AddLog(this IPartContainer container)
        {
            return container.AddLog(DefaultMaxLines);
        }

        public static LogPart AddLog(this IPartContainer container, Bindable<int> maxLines)
        {
            return container.Place(new LogPart(maxLines));
        }
    }
}
