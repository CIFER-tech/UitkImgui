using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class IntFieldPart : ValuePart<int, string>
    {
        internal IntFieldPart(Bindable<string> label, int initialValue) : base("IntField", label, initialValue)
        {
            var field = Root.Q<IntegerField>("input");
            BindField(field);
            field.AddManipulator(NumberDragManipulator.ForInt(field));
            BindCurrent(() => Value.Value.ToString());
            RefreshCurrentOn(Value);
        }
    }
}
