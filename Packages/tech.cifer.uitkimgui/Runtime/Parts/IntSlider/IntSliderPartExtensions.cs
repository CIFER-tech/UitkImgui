namespace UitkImgui
{
    public static class IntSliderPartExtensions
    {
        public static IntSliderPart AddIntSlider(
            this IPartContainer container, Bindable<string> label, Bindable<int> min, Bindable<int> max, int initialValue)
        {
            return container.Place(new IntSliderPart(label, min, max, initialValue));
        }
    }
}
