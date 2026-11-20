namespace UitkImgui
{
    public interface IPartContainer
    {
        TPart Add<TPart>(TPart part) where TPart : UIPart;
    }
}
