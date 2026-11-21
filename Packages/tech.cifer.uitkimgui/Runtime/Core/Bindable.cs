using R3;

namespace UitkImgui
{
    public readonly struct Bindable<T>
    {
        private readonly T constant;
        private readonly ReadOnlyReactiveProperty<T> source;

        private Bindable(T constant, ReadOnlyReactiveProperty<T> source)
        {
            this.constant = constant;
            this.source = source;
        }

        public static implicit operator Bindable<T>(T value)
        {
            return new Bindable<T>(value, null);
        }

        public static implicit operator Bindable<T>(ReadOnlyReactiveProperty<T> source)
        {
            return new Bindable<T>(default, source);
        }

        public Observable<T> AsObservable()
        {
            return source != null ? source : Observable.Return(constant);
        }
    }
}
