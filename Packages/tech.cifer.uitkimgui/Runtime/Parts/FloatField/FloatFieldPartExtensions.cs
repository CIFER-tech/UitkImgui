namespace UitkImgui
{
    public static class FloatFieldPartExtensions
    {
        public static FloatFieldPart AddFloatField(this IPartContainer container, Bindable<string> label, float initialValue = 0f)
        {
            return container.Place(new FloatFieldPart(label, initialValue));
        }
    }
}
