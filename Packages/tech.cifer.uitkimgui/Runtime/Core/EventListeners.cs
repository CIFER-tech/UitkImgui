using System;

namespace UitkImgui
{
    // multicast delegate をそのまま呼ぶと、1 つの例外で残りが呼ばれない。
    // 呼ぶたびに GetInvocationList で確保しないように、一覧は登録が変わるまで使い回す
    internal sealed class EventListeners<TDelegate> where TDelegate : Delegate
    {
        private TDelegate combined;
        private Delegate[] cachedList;

        internal Delegate[] List => cachedList ??= combined?.GetInvocationList() ?? Array.Empty<Delegate>();

        internal void Add(TDelegate listener)
        {
            combined = (TDelegate)Delegate.Combine(combined, listener);
            cachedList = null;
        }

        internal void Remove(TDelegate listener)
        {
            combined = (TDelegate)Delegate.Remove(combined, listener);
            cachedList = null;
        }

        internal void Clear()
        {
            combined = null;
            cachedList = null;
        }
    }
}
