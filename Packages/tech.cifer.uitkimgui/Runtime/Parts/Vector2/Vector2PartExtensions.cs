using UnityEngine;

namespace UitkImgui
{
    public static class Vector2PartExtensions
    {
        public static Vector2Part AddVector2(this IPartContainer container, Bindable<string> label, Vector2 initialValue = default)
        {
            return container.AddVector2(label, initialValue, "X", "Y");
        }

        public static Vector2Part AddVector2(
            this IPartContainer container,
            Bindable<string> label,
            Vector2 initialValue,
            Bindable<string> labelX,
            Bindable<string> labelY)
        {
            return container.Place(new Vector2Part(label, initialValue, labelX, labelY));
        }
    }
}
