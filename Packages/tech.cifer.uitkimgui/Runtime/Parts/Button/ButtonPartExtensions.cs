using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;

namespace UitkImgui
{
    public static class ButtonPartExtensions
    {
        public static ButtonPart AddButton(this IPartContainer container, Bindable<string> label)
        {
            return container.Add(new ButtonPart(label));
        }

        public static async UniTask OnClickAsync(this ButtonPart button, CancellationToken cancellationToken = default)
        {
            try
            {
                await button.OnClick.FirstAsync(cancellationToken);
            }
            catch (InvalidOperationException)
            {
                // 押される前にパーツが破棄されたときは、エラーではなく、キャンセルとして扱う
                throw new OperationCanceledException(cancellationToken);
            }
        }
    }
}
