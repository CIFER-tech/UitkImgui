using System;
using UnityEngine;

namespace UitkImgui
{
    public static class DisposableExtensions
    {
        /// <summary>一度もアクティブになっていない GameObject は、破棄しても Dispose されないことがある。</summary>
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
