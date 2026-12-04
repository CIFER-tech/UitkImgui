using System;
using R3;

namespace UitkImgui
{
    // 作り替えの途中で、R3 のままのコードをつなぐ。本体から R3 を外すときに消す
    internal static class R3Bridge
    {
        internal static Observable<T> AsObservable<T>(this ReadOnlyUiValue<T> source)
        {
            return Observable.Create<T, ReadOnlyUiValue<T>>(source, (observer, value) => value.Subscribe(observer.OnNext));
        }

        internal static Observable<Unit> AsUnitObservable<T>(this ReadOnlyUiValue<T> source)
        {
            return source.AsObservable().Select(_ => Unit.Default);
        }

        internal static T AddTo<T>(this T disposable, DisposableBag bag) where T : IDisposable
        {
            bag.Add(disposable);
            return disposable;
        }
    }
}
