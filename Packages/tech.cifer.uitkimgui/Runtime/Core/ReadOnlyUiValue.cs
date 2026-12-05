using System;
using System.Collections.Generic;
using UnityEngine;

namespace UitkImgui
{
    // C# はインタフェースからの暗黙変換を定義できないので、Bindable<T> へ変換する元として、このクラスを置く
    public abstract class ReadOnlyUiValue<T> : IReadOnlyUiValue<T>, IDisposable
    {
        // multicast delegate は、例外を登録先ごとに受けようとすると呼ぶたびに確保するので、一覧で持つ。
        // 通知中に外れた登録は、添字がずれないように、いったん null にする
        private readonly List<Action<T>> listeners = new();
        private int publishVersion;
        private int publishDepth;
        private bool hasVacancy;

        private protected ReadOnlyUiValue()
        {
        }

        public T Value => GetValue();

        private protected bool HasListeners
        {
            get
            {
                foreach (var listener in listeners)
                {
                    if (listener != null)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public event Action<T> Changed
        {
            add => AddListener(value);
            remove => RemoveListener(value);
        }

        public IDisposable Subscribe(Action<T> onNext)
        {
            AddListener(onNext);
            Invoke(onNext, Value);
            return new UiValueSubscription<T>(this, onNext);
        }

        public virtual void Dispose()
        {
            publishVersion++;
            listeners.Clear();
        }

        private protected abstract T GetValue();

        private protected virtual void PrepareForListener()
        {
        }

        private protected void Publish(T value)
        {
            var version = ++publishVersion;
            var count = listeners.Count;
            publishDepth++;
            // 通知中に値が変わると、内側の通知が全員に新しい値を届けるので、古い値の通知は打ち切る
            for (var i = 0; i < count && version == publishVersion; i++)
            {
                var listener = listeners[i];
                if (listener != null)
                {
                    Invoke(listener, value);
                }
            }
            publishDepth--;
            if (publishDepth == 0 && hasVacancy)
            {
                listeners.RemoveAll(listener => listener == null);
                hasVacancy = false;
            }
        }

        private void AddListener(Action<T> listener)
        {
            PrepareForListener();
            listeners.Add(listener);
        }

        internal void RemoveListener(Action<T> listener)
        {
            var index = listeners.LastIndexOf(listener);
            if (index < 0)
            {
                return;
            }
            if (publishDepth > 0)
            {
                listeners[index] = null;
                hasVacancy = true;
            }
            else
            {
                listeners.RemoveAt(index);
            }
        }

        private static void Invoke(Action<T> listener, T value)
        {
            try
            {
                listener(value);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
