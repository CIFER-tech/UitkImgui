namespace UitkImgui
{
    public sealed class LabelPart : CurrentPart<string>
    {
        internal LabelPart(Bindable<string> text) : base("Label", text)
        {
            BindCurrent(Label);
        }
    }
}
