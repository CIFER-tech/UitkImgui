namespace UitkImgui
{
    public static class FoldoutPartExtensions
    {
        public static FoldoutPart AddFoldout(this IPartContainer container, Bindable<string> label, bool isExpanded = true)
        {
            return container.Place(new FoldoutPart(label, isExpanded));
        }
    }
}
