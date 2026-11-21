using System;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class Vector4Part : VectorPart<Vector4>
    {
        internal Vector4Part(
            Bindable<string> label,
            Vector4 initialValue,
            Bindable<string> labelX,
            Bindable<string> labelY,
            Bindable<string> labelZ,
            Bindable<string> labelW)
            : base("Vector4", label, initialValue, new[] { labelX, labelY, labelZ, labelW })
        {
            BindField(Root.Q<Vector4Field>("input"));
            BindCurrent(Value.Select(value =>
                FormattableString.Invariant($"({value.x:0.###}, {value.y:0.###}, {value.z:0.###}, {value.w:0.###})")));
        }
    }
}
