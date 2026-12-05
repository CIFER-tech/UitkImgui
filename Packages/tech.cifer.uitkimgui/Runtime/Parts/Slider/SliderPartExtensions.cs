namespace UitkImgui
{
    public static class SliderPartExtensions
    {
        public static SliderPart AddSlider(
            this IPartContainer container, Bindable<string> label, Bindable<float> min, Bindable<float> max, float initialValue)
        {
            return container.Place(new SliderPart(label, min, max, initialValue));
        }
    }
}
