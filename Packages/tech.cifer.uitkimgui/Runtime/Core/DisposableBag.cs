using System;
using System.Collections.Generic;

namespace UitkImgui
{
    // R3 の DisposableBag と名前がぶつかるので、公開しない
    internal sealed class DisposableBag : IDisposable
    {
        private readonly List<IDisposable> items = new();
        private bool isDisposed;

        internal void Add(IDisposable item)
        {
            if (isDisposed)
            {
                item.Dispose();
                return;
            }
            items.Add(item);
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }
            isDisposed = true;
            foreach (var item in items)
            {
                item.Dispose();
            }
            items.Clear();
        }
    }
}
