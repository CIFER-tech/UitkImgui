using System;
using R3;

namespace UitkImgui
{
    // ドラッグ中の Value の変更ごとに、誰も読まない文字列を作って確保しないよう、読まれるまで整形を遅らせる
    internal sealed class LazyCurrent<T> : ReadOnlyReactiveProperty<T>
    {
        private readonly ReactiveProperty<T> published = new();
        private Func<T> format;
        private bool isStale;
        private int observerCount;

        public override T CurrentValue
        {
            get
            {
                Refresh();
                return published.Value;
            }
        }

        internal void Set(T value)
        {
            isStale = false;
            published.Value = value;
        }

        internal void BindFormat(Func<T> newFormat)
        {
            format = newFormat;
            MarkStale();
        }

        internal void MarkStale()
        {
            isStale = true;
            if (observerCount > 0)
            {
                Refresh();
            }
        }

        protected override IDisposable SubscribeCore(Observer<T> observer)
        {
            Refresh();
            observerCount++;
            // observer は Subscribe が購読の解除を割り当て済みなので、そのまま渡さず、通知だけを中継する
            var subscription = published.Subscribe(
                observer.OnNext,
                observer.OnErrorResume,
                result => observer.OnCompleted(result));
            return Disposable.Create(() =>
            {
                subscription.Dispose();
                observerCount--;
            });
        }

        public override void Dispose()
        {
            // 破棄したあとに読むと整形の結果を書き込めないので、最後の値を先に作っておく
            Refresh();
            published.Dispose();
        }

        private void Refresh()
        {
            if (!isStale || format == null)
            {
                return;
            }
            isStale = false;
            published.Value = format();
        }
    }
}
