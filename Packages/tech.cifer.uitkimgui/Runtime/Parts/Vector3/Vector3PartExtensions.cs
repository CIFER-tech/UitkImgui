using UnityEngine;

namespace UitkImgui
{
    public static class Vector3PartExtensions
    {
        public static Vector3Part AddVector3(this IPartContainer container, Bindable<string> label, Vector3 initialValue = default)
        {
            return container.AddVector3(label, initialValue, "X", "Y", "Z");
        }

        public static Vector3Part AddVector3(
            this IPartContainer container,
            Bindable<string> label,
            Vector3 initialValue,
            Bindable<string> labelX,
            Bindable<string> labelY,
            Bindable<string> labelZ)
        {
            return container.Place(new Vector3Part(label, initialValue, labelX, labelY, labelZ));
        }
    }
}
