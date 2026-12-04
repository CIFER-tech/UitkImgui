namespace UitkImgui
{
    public static class StartStopButtonPartExtensions
    {
        public static StartStopButtonPart AddStartStopButton(this IPartContainer container)
        {
            return container.Add(new StartStopButtonPart());
        }
    }
}
