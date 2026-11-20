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
            return await buttonRow.OnClick.FirstAsync(cancellationToken);
        }
    }
}
