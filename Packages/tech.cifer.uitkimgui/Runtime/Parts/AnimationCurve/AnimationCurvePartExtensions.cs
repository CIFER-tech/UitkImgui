using UnityEngine;

namespace UitkImgui
{
    public static class AnimationCurvePartExtensions
    {
        public static AnimationCurvePart AddAnimationCurve(
            this IPartContainer container, Bindable<string> label, AnimationCurve initialCurve = null)
        {
            return container.Place(new AnimationCurvePart(label, initialCurve));
        }
    }
}
