using System.Threading;
using UnityEngine;

namespace UitkImgui
{
    public static class StartStopButtonPartExtensions
    {
        public static StartStopButtonPart AddStartStopButton(this IPartContainer container)
        {
            return container.Add(new StartStopButtonPart());
        }

        /// <summary>次に押されるまで待つ。押される前にパーツが破棄されたときも、キャンセルになる。</summary>
        public static async Awaitable OnClickAsync(this StartStopButtonPart button, CancellationToken cancellationToken = default)
        {
            await button.WaitForClickAsync(cancellationToken);
        }
    }
}
