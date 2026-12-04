using System;

namespace UitkImgui
{
    // 引数が固定値でも後から変わる値でも、Add 系のオーバーロードを増やさずに受けるための型
    public readonly struct Bindable<T>
    {
        private readonly T constant;
        private readonly Func<Action<T>, IDisposable> subscribeToSource;

        private Bindable(T constant, Func<Action<T>, IDisposable> subscribeToSource)
        {
            this.constant = constant;
            this.subscribeToSource = subscribeToSource;
        }

        public static implicit operator Bindable<T>(T value)
        {
            return new Bindable<T>(value, null);
        }

        public static implicit operator Bindable<T>(ReadOnlyUiValue<T> source)
        {
            return source != null ? From(source) : default;
        }

        /// <summary>利用側が実装した <see cref="IReadOnlyUiValue{T}"/> は暗黙変換できないので、これで作る。</summary>
        public static Bindable<T> From(IReadOnlyUiValue<T> source)
        {
            return source != null ? new Bindable<T>(default, source.Subscribe) : default;
        }

        // subscribeToSource は、今の値をすぐに流し、その後の変更も流す
        internal static Bindable<T> FromSubscribe(Func<Action<T>, IDisposable> subscribeToSource)
        {
            return new Bindable<T>(default, subscribeToSource);
        }

        /// <summary>今の値をすぐに流し、その後の変更も流す。</summary>
        public IDisposable Subscribe(Action<T> onNext)
        {
            if (subscribeToSource != null)
            {
                return subscribeToSource(onNext);
            }
            onNext(constant);
            return EmptyDisposable.Instance;
        }
    }
}
