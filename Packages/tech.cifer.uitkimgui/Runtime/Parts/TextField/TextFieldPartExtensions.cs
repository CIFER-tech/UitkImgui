namespace UitkImgui
{
    public static class TextFieldPartExtensions
    {
        public static TextFieldPart AddTextField(this IPartContainer container, Bindable<string> label, string initialValue = "")
        {
            return container.Add(new TextFieldPart(label, initialValue));
        }
    }
}
