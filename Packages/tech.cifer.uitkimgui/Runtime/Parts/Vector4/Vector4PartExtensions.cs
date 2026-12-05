using UnityEngine;

namespace UitkImgui
{
    public static class Vector4PartExtensions
    {
        public static Vector4Part AddVector4(this IPartContainer container, Bindable<string> label, Vector4 initialValue = default)
        {
            return container.AddVector4(label, initialValue, "X", "Y", "Z", "W");
        }

        public static Vector4Part AddVector4(
            this IPartContainer container,
            Bindable<string> label,
            Vector4 initialValue,
            Bindable<string> labelX,
            Bindable<string> labelY,
            Bindable<string> labelZ,
            Bindable<string> labelW)
        {
            return container.Place(new Vector4Part(label, initialValue, labelX, labelY, labelZ, labelW));
        }
    }
}
