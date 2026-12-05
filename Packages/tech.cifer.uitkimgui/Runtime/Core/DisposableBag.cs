using System;
using System.Collections.Generic;

namespace UitkImgui
{
    // R3 の DisposableBag と名前がぶつかるので、公開しない
    internal sealed class DisposableBag : IDisposable
    {
        private readonly List<IDisposable> items = new();
        private bool isDisposed;

        internal bool IsDisposed => isDisposed;

        internal void Add(IDisposable item)
        {
            if (isDisposed)
            {
                item.Dispose();
                return;
            }
            items.Add(item);
        }

        internal void Remove(IDisposable item)
        {
            // 破棄の途中は、一覧を回しているので、変えない
            if (!isDisposed)
            {
                items.Remove(item);
            }
        }

        internal void Clear()
        {
            foreach (var item in items)
            {
                item.Dispose();
            }
            items.Clear();
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }
            isDisposed = true;
            Clear();
        }
    }
}
