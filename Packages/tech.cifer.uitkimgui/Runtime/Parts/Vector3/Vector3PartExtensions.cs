using UnityEngine;

namespace UitkImgui
{
    public static class Vector3PartExtensions
    {
        public static Vector3Part AddVector3(this IPartContainer container, Bindable<string> label, Vector3 initialValue = default)
        {
            return container.Add(new Vector3Part(label, initialValue));
        }
    }
}
