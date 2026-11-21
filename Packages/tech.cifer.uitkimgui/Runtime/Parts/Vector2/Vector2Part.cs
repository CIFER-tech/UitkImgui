using System;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class Vector2Part : ValuePart<Vector2, string>
    {
        internal Vector2Part(Bindable<string> label, Vector2 initialValue) : base("Vector2", label, initialValue)
        {
            BindField(Root.Q<Vector2Field>("input"));
            BindCurrent(Value.Select(value => FormattableString.Invariant($"({value.x:0.###}, {value.y:0.###})")));
        }
    }
}
