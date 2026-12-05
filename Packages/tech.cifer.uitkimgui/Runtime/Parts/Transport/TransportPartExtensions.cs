using System.Threading;
using System.Threading.Tasks;

namespace UitkImgui
{
    public static class TransportPartExtensions
    {
        public static TransportPart AddTransport(
            this IPartContainer container, Bindable<float> duration, Bindable<float> frameRate, float initialTime = 0f)
        {
            return container.Place(new TransportPart(duration, frameRate, initialTime));
        }

        /// <summary>押される前にパーツが破棄されたときは、キャンセルになる。</summary>
        public static Task OnRecordClickAsync(this TransportPart transport, CancellationToken cancellationToken = default)
        {
            return transport.WaitForRecordClickAsync(cancellationToken);
        }
    }
}
