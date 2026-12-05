using System.Threading;
using System.Threading.Tasks;

namespace UitkImgui
{
    public static class RecordButtonPartExtensions
    {
        public static RecordButtonPart AddRecordButton(this IPartContainer container)
        {
            return container.Place(new RecordButtonPart());
        }

        /// <summary>押される前にパーツが破棄されたときは、キャンセルになる。</summary>
        public static Task OnClickAsync(this RecordButtonPart button, CancellationToken cancellationToken = default)
        {
            return button.WaitForClickAsync(cancellationToken);
        }
    }
}
