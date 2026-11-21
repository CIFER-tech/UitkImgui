namespace UitkImgui
{
    public static class IntFieldPartExtensions
    {
        public static IntFieldPart AddIntField(this IPartContainer container, Bindable<string> label, int initialValue = 0)
        {
            return container.Add(new IntFieldPart(label, initialValue));
        }
    }
}
