using System;

namespace UitkImgui
{
    internal sealed class UiValueSubscription<T> : IDisposable
    {
        private ReadOnlyUiValue<T> source;
        private readonly Action<T> listener;

        internal UiValueSubscription(ReadOnlyUiValue<T> source, Action<T> listener)
        {
            this.source = source;
            this.listener = listener;
        }

        public void Dispose()
        {
            // 2 回目の Dispose で、同じ関数のほかの登録まで外さないようにする
            source?.RemoveListener(listener);
            source = null;
        }
    }
}
