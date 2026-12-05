using System.Globalization;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class FloatFieldPart : ValuePart<float, string>
    {
        internal FloatFieldPart(Bindable<string> label, float initialValue) : base("FloatField", label, initialValue)
        {
            var field = Root.Q<FloatField>("input");
            BindField(field);
            field.AddManipulator(NumberDragManipulator.ForFloat(field));
            BindCurrent(() => Value.Value.ToString("0.###", CultureInfo.InvariantCulture));
            RefreshCurrentOn(Value);
        }
    }
}
