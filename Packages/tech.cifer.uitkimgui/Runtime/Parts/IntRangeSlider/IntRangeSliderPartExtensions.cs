using UnityEngine;

namespace UitkImgui
{
    public static class IntRangeSliderPartExtensions
    {
        public static IntRangeSliderPart AddIntRangeSlider(
            this IPartContainer container, Bindable<string> label, Bindable<int> min, Bindable<int> max, Vector2Int initialValue)
        {
            return container.Place(new IntRangeSliderPart(label, min, max, initialValue));
        }
    }
}
