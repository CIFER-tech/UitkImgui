using System.Threading;
using System.Threading.Tasks;

namespace UitkImgui
{
    public static class ButtonPartExtensions
    {
        public static ButtonPart AddButton(this IPartContainer container, Bindable<string> label)
        {
            return container.Place(new ButtonPart(label));
        }

        /// <summary>次に押されるまで待つ。押される前にパーツが破棄されたときも、キャンセルになる。</summary>
        public static Task OnClickAsync(this ButtonPart button, CancellationToken cancellationToken = default)
        {
            return button.WaitForClickAsync(cancellationToken);
        }
    }
}
