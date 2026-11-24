using System;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class Vector3Part : VectorPart<Vector3>
    {
        internal Vector3Part(
            Bindable<string> label, Vector3 initialValue, Bindable<string> labelX, Bindable<string> labelY, Bindable<string> labelZ)
            : base("Vector3", label, initialValue, new[] { labelX, labelY, labelZ })
        {
            BindField(Root.Q<Vector3Field>("input"));
            BindCurrent(
                () => FormattableString.Invariant($"({Value.Value.x:0.###}, {Value.Value.y:0.###}, {Value.Value.z:0.###})"),
                Value.AsUnitObservable());
        }
    }
}
