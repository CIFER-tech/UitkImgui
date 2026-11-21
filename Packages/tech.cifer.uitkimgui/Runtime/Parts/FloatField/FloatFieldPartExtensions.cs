namespace UitkImgui
{
    public static class FloatFieldPartExtensions
    {
        public static FloatFieldPart AddFloatField(this IPartContainer container, Bindable<string> label, float initialValue = 0f)
        {
            return container.Add(new FloatFieldPart(label, initialValue));
        }
    }
}
