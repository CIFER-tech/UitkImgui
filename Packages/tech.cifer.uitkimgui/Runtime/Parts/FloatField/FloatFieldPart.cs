using System.Globalization;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class FloatFieldPart : ValuePart<float, string>
    {
        internal FloatFieldPart(Bindable<string> label, float initialValue) : base("FloatField", label, initialValue)
        {
            BindField(Root.Q<FloatField>("input"));
            BindCurrent(Value.Select(value => value.ToString("0.###", CultureInfo.InvariantCulture)));
        }
    }
}
