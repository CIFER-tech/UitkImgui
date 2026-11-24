namespace UitkImgui
{
    public static class TransportPartExtensions
    {
        public static TransportPart AddTransport(
            this IPartContainer container, Bindable<float> duration, Bindable<float> frameRate, float initialTime = 0f)
        {
            return container.Add(new TransportPart(duration, frameRate, initialTime));
        }
    }
}
