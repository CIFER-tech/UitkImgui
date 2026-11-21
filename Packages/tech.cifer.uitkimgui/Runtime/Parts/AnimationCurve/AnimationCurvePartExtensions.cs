using UnityEngine;

namespace UitkImgui
{
    public static class AnimationCurvePartExtensions
    {
        public static AnimationCurvePart AddAnimationCurve(
            this IPartContainer container, Bindable<string> label, AnimationCurve initialCurve = null)
        {
            return container.Add(new AnimationCurvePart(label, initialCurve));
        }
    }
}
