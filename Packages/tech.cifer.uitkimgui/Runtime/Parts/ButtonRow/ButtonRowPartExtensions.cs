using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;

namespace UitkImgui
{
    public static class ButtonRowPartExtensions
    {
        public static ButtonRowPart AddButtonRow(this IPartContainer container, Bindable<IReadOnlyList<string>> names)
        {
            return container.Add(new ButtonRowPart(names));
        }

        public static async UniTask<int> OnClickAsync(this ButtonRowPart buttonRow, CancellationToken cancellationToken = default)
        {
            try
            {
                return await buttonRow.OnClick.FirstAsync(cancellationToken);
            }
            catch (InvalidOperationException)
            {
                // 押される前にパーツが破棄されたときは、エラーではなく、キャンセルとして扱う
                throw new OperationCanceledException(cancellationToken);
            }
        }
    }
}
