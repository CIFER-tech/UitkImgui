namespace UitkImgui
{
    public sealed class HeaderPart : CurrentPart<string>
    {
        internal HeaderPart(Bindable<string> text) : base("Header", text)
        {
            BindCurrent(Label);
        }
    }
}
