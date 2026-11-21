using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class TextFieldPart : ValuePart<string, string>
    {
        internal TextFieldPart(Bindable<string> label, string initialValue) : base("TextField", label, initialValue)
        {
            BindField(Root.Q<TextField>("input"));
            BindCurrent(Value);
        }
    }
}
