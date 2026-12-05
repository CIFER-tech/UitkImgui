using System;
using System.Collections.Generic;

namespace UitkImgui
{
    // ドラッグ中の Value の変更ごとに、誰も読まない文字列を作って確保しないよう、読まれるまで整形を遅らせる
    internal sealed class LazyCurrent<T> : ReadOnlyUiValue<T>
    {
        private T published;
        private Func<T> format;
        private bool isStale;

        internal void Set(T value)
        {
            isStale = false;
            PublishIfChanged(value);
        }

        internal void BindFormat(Func<T> newFormat)
        {
            format = newFormat;
            MarkStale();
        }

        internal void MarkStale()
        {
            isStale = true;
            if (HasListeners)
            {
                Refresh();
            }
        }

        private protected override T GetValue()
        {
            Refresh();
            return published;
        }

        // 足される登録先に今の値を流す前に、ほかの登録先へ古いままの値を配り終える
        private protected override void PrepareForListener()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (!isStale || format == null)
            {
                return;
            }
            isStale = false;
            PublishIfChanged(format());
        }

        private void PublishIfChanged(T value)
        {
            if (EqualityComparer<T>.Default.Equals(published, value))
            {
                return;
            }
            published = value;
            Publish(value);
        }
    }
}
