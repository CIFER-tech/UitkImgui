using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class TogglePart : ValuePart<bool, string>
    {
        internal TogglePart(Bindable<string> label, bool initialValue) : base("Toggle", label, initialValue)
        {
            BindField(Root.Q<Toggle>("input"));
            BindCurrent(Value.AsObservable().Select(isOn => isOn ? "ON" : "OFF"));
        }
    }
}
