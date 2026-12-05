using System;
using System.Collections.Generic;
using UnityEngine;

namespace UitkImgui
{
    public sealed class UIGenre : IDisposable
    {
        private readonly UIRoot root;
        private readonly Dictionary<string, UIWindow> windowsByName = new();
        private bool isDisposed;

        public string Name { get; }
        // 帯の並び順。小さいほど上で、同じ値は作った順。負の値で、指定のないものより上へ置ける
        public UiValue<sbyte> Order { get; }

        // Disposed の通知は破棄の最後なので、破棄の途中かどうかは、これで調べる
        internal bool IsDisposed => isDisposed;

        internal Dictionary<string, UIWindow>.ValueCollection Windows => windowsByName.Values;

        internal event Action<UIGenre> Disposed;

        internal UIGenre(UIRoot root, string name, sbyte order)
        {
            this.root = root;
            Name = name;
            Order = new UiValue<sbyte>(order);
        }

        public UIWindow AddWindow(string windowName, sbyte order = 0)
        {
            return GetOrCreateWindow(windowName, null, true, order);
        }

        // defaultSize は保存した状態がないとき、isVisible は保存した開閉がないときだけ効く
        public UIWindow AddWindow(string windowName, Vector2 defaultSize, bool isVisible = true, sbyte order = 0)
        {
            return GetOrCreateWindow(windowName, defaultSize, isVisible, order);
        }

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }
            isDisposed = true;

            // 窓の Dispose が windowsByName から自分を外すので、写しを回す
            foreach (var window in new List<UIWindow>(windowsByName.Values))
            {
                window.Dispose();
            }
            windowsByName.Clear();
            Order.Dispose();
            Disposed?.Invoke(this);
        }

        private UIWindow GetOrCreateWindow(string windowName, Vector2? defaultSize, bool isVisible, sbyte order)
        {
            if (isDisposed)
            {
                throw new ObjectDisposedException(nameof(UIGenre));
            }
            // 破棄の途中でも、まだ破棄していないジャンルからは呼べる。返す窓は直後に破棄されるので、AddGenre と同じく断る
            root.ThrowIfDestroying();

            if (windowsByName.TryGetValue(windowName, out var existing) && !existing.IsDisposed)
            {
                return existing;
            }

            var window = root.CreateWindow(this, windowName, defaultSize, isVisible, order);
            // 破棄の途中に同じ名前で作り直すと、新しい窓が先に登録されているので、自分のときだけ外す
            window.Disposed += disposed =>
            {
                if (windowsByName.TryGetValue(disposed.WindowName, out var registered) && registered == disposed)
                {
                    windowsByName.Remove(disposed.WindowName);
                }
            };
            windowsByName[windowName] = window;
            return window;
        }
    }
}
