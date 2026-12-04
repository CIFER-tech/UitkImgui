using System;
using UnityEngine;

namespace UitkImgui
{
    public static class DisposableExtensions
    {
        /// <summary><paramref name="owner"/> が破棄されるときに Dispose する。</summary>
        public static T AddTo<T>(this T disposable, MonoBehaviour owner) where T : IDisposable
        {
            owner.destroyCancellationToken.Register(state => ((IDisposable)state).Dispose(), disposable);
            return disposable;
        }
    }
}
