using UnityEngine;

namespace UitkImgui
{
    public static class RangeSliderPartExtensions
    {
        public static RangeSliderPart AddRangeSlider(
            this IPartContainer container, Bindable<string> label, Bindable<float> min, Bindable<float> max, Vector2 initialValue)
        {
            return container.Place(new RangeSliderPart(label, min, max, initialValue));
        }
    }
}
