using R3;

namespace UitkImgui.R3
{
    public static class ReactivePropertyBindableExtensions
    {
        public static Bindable<T> ToBindable<T>(this ReadOnlyReactiveProperty<T> source)
        {
            return source != null ? Bindable<T>.FromSubscribe(onNext => source.Subscribe(onNext)) : default;
        }
    }
}
