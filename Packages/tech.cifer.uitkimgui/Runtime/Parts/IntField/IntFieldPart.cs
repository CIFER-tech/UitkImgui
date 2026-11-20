using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class IntFieldPart : ValuePart<int, string>
    {
        internal IntFieldPart(Bindable<string> label, int initialValue) : base("IntField", label, initialValue)
        {
            BindField(Root.Q<IntegerField>("input"));
            BindCurrent(Value.Select(value => value.ToString()));
        }
    }
}
