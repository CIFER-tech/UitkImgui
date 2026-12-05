namespace UitkImgui
{
    public interface IPartContainer
    {
        internal TPart Place<TPart>(TPart part) where TPart : UIPart;
    }
}
