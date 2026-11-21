using UnityEngine;

namespace UitkImgui
{
    public static class Vector2PartExtensions
    {
        public static Vector2Part AddVector2(this IPartContainer container, Bindable<string> label, Vector2 initialValue = default)
        {
            return container.Add(new Vector2Part(label, initialValue));
        }
    }
}
