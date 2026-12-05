using System.Threading;
using UnityEngine;

namespace UitkImgui
{
    public static class RecordButtonPartExtensions
    {
        public static RecordButtonPart AddRecordButton(this IPartContainer container)
        {
            return container.Add(new RecordButtonPart());
        }

        /// <summary>押される前にパーツが破棄されたときは、キャンセルになる。</summary>
        public static async Awaitable OnClickAsync(this RecordButtonPart button, CancellationToken cancellationToken = default)
        {
            await button.WaitForClickAsync(cancellationToken);
        }
    }
}
