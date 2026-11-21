using System;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class Vector3Part : ValuePart<Vector3, string>
    {
        internal Vector3Part(Bindable<string> label, Vector3 initialValue) : base("Vector3", label, initialValue)
        {
            BindField(Root.Q<Vector3Field>("input"));
            BindCurrent(Value.Select(value => FormattableString.Invariant($"({value.x:0.###}, {value.y:0.###}, {value.z:0.###})")));
        }
    }
}
