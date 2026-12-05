using System;
using R3;

namespace UitkImgui.R3
{
    public static class UiValueObservableExtensions
    {
        /// <summary>購読した時点の値を流し、その後の変更も流す。完了は流れない。</summary>
        public static Observable<T> AsObservable<T>(this IReadOnlyUiValue<T> source)
        {
            return Observable.Create<T, IReadOnlyUiValue<T>>(source, (observer, value) => value.Subscribe(observer.OnNext));
        }

        /// <summary>どちらに書いても、もう一方へ反映される。戻り値を Dispose すると、同期をやめる。</summary>
        public static ReactiveProperty<T> ToReactiveProperty<T>(this UiValue<T> source)
        {
            var property = new SyncedReactiveProperty<T>(source);
            var subscription = source.Subscribe(value => property.Value = value);
            property.Subscribe(_ => { }, _ =>
            {
                subscription.Dispose();
                property.StopWritingSource();
            });
            return property;
        }
    }
}
