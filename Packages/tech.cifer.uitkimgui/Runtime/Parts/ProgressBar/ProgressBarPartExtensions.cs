namespace UitkImgui
{
    public static class ProgressBarPartExtensions
    {
        public static ProgressBarPart AddProgressBar(
            this IPartContainer container, Bindable<string> label, Bindable<float> min, Bindable<float> max, float initialValue = 0f)
        {
            return container.Place(new ProgressBarPart(label, min, max, initialValue));
        }
    }
}
