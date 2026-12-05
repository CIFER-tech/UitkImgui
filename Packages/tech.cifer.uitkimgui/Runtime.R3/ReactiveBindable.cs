using R3;

namespace UitkImgui.R3
{
    // このアセンブリの Add 系の引数の型。固定値、UiValue、ReadOnlyReactiveProperty を、引数ごとに混ぜて渡せる。
    // Bindable<T> からの変換があるので、固定値と UiValue だけの呼び出しは、本体の Add 系が選ばれ、曖昧にならない
    public readonly struct ReactiveBindable<T>
    {
        internal Bindable<T> Source { get; }

        private ReactiveBindable(Bindable<T> source)
        {
            Source = source;
        }

        public static implicit operator ReactiveBindable<T>(T value)
        {
            return new ReactiveBindable<T>(value);
        }

        public static implicit operator ReactiveBindable<T>(Bindable<T> source)
        {
            return new ReactiveBindable<T>(source);
        }

        public static implicit operator ReactiveBindable<T>(ReadOnlyUiValue<T> source)
        {
            return new ReactiveBindable<T>(source);
        }

        public static implicit operator ReactiveBindable<T>(ReadOnlyReactiveProperty<T> source)
        {
            return new ReactiveBindable<T>(source.ToBindable());
        }
    }
}
