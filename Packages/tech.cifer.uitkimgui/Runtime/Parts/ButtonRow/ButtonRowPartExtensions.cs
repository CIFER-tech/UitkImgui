using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace UitkImgui
{
    public static class ButtonRowPartExtensions
    {
        public static ButtonRowPart AddButtonRow(this IPartContainer container, Bindable<IReadOnlyList<string>> names)
        {
            return container.Place(new ButtonRowPart(names));
        }

        /// <summary>次に押されるまで待ち、押した番号を返す。押される前にパーツが破棄されたときも、キャンセルになる。</summary>
        public static Task<int> OnClickAsync(this ButtonRowPart buttonRow, CancellationToken cancellationToken = default)
        {
            return buttonRow.WaitForClickAsync(cancellationToken);
        }
    }
}
