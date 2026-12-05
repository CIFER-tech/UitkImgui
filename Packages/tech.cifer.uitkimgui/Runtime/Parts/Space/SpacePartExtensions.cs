namespace UitkImgui
{
    public static class SpacePartExtensions
    {
        private const float DefaultHeight = 8f;

        public static SpacePart AddSpace(this IPartContainer container)
        {
            return container.AddSpace(DefaultHeight);
        }

        public static SpacePart AddSpace(this IPartContainer container, Bindable<float> height)
        {
            return container.Place(new SpacePart(height));
        }
    }
}
