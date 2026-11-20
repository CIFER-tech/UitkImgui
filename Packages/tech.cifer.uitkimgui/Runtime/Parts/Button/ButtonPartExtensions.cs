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
            await button.OnClick.FirstAsync(cancellationToken);
        }
    }
}
