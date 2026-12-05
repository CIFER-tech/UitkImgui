using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class Vector2Part : VectorPart<Vector2>
    {
        internal Vector2Part(Bindable<string> label, Vector2 initialValue, Bindable<string> labelX, Bindable<string> labelY)
            : base("Vector2", label, initialValue, new[] { labelX, labelY })
        {
            BindField(Root.Q<Vector2Field>("input"));
            BindCurrent(() => FormattableString.Invariant($"({Value.Value.x:0.###}, {Value.Value.y:0.###})"));
            RefreshCurrentOn(Value);
        }
    }
}
