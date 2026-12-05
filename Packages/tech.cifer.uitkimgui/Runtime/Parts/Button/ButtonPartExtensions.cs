using System.Threading;
using UnityEngine;

namespace UitkImgui
{
    public static class ButtonPartExtensions
    {
        public static ButtonPart AddButton(this IPartContainer container, Bindable<string> label)
        {
            return container.Add(new ButtonPart(label));
        }

        /// <summary>次に押されるまで待つ。押される前にパーツが破棄されたときも、キャンセルになる。</summary>
        public static async Awaitable OnClickAsync(this ButtonPart button, CancellationToken cancellationToken = default)
        {
            await button.WaitForClickAsync(cancellationToken);
        }
    }
}
