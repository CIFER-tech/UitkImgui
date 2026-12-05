using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class TogglePart : ValuePart<bool, string>
    {
        internal TogglePart(Bindable<string> label, bool initialValue) : base("Toggle", label, initialValue)
        {
            BindField(Root.Q<Toggle>("input"));
            Disposables.Add(Value.Subscribe(isOn => SetCurrent(isOn ? "ON" : "OFF")));
        }
    }
}
