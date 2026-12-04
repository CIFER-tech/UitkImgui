using System;
using UnityEngine;

namespace UitkImgui
{
    public static class DisposableExtensions
    {
        /// <summary><paramref name="owner"/> が破棄されるときに Dispose する。</summary>
        public static T AddTo<T>(this T disposable, MonoBehaviour owner) where T : IDisposable
        {
            // 破棄済みの owner の destroyCancellationToken は、例外になることがある
            if (owner == null)
            {
                disposable.Dispose();
                return disposable;
            }
            owner.destroyCancellationToken.Register(state => ((IDisposable)state).Dispose(), disposable);
            return disposable;
        }
    }
}
