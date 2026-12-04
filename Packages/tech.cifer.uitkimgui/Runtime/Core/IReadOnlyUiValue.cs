using System;

namespace UitkImgui
{
    public interface IReadOnlyUiValue<T>
    {
        T Value { get; }

        /// <summary>登録した時点の値は流さない。それも要るときは <see cref="Subscribe"/> を使う。</summary>
        event Action<T> Changed;

        /// <summary>今の値をすぐに流し、その後の変更も流す。</summary>
        IDisposable Subscribe(Action<T> onNext);
    }
}
