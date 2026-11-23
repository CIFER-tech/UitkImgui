using UnityEngine.UIElements;

namespace UitkImgui
{
    internal static class ScrollerKnob
    {
        private const string KnobClassName = "unity-base-slider__dragger";
        private const string TrackClassName = "unity-base-slider__drag-container";

        // 内容が収まるとき、ScrollView はつまみを隠す。バーの全長のつまみとして出し続ける
        internal static void KeepVisible(ScrollView scrollView)
        {
            var slider = scrollView.verticalScroller.slider;
            var knob = slider.Q(className: KnobClassName);
            var track = slider.Q(className: TrackClassName);

            // 窓の高さを変えたときは、軌道の高さが変わるので、つまみの高さも合わせ直す
            track.RegisterCallback<GeometryChangedEvent>(_ => FillTrackIfContentFits(scrollView, knob, track));
            knob.RegisterCallback<GeometryChangedEvent>(_ => FillTrackIfContentFits(scrollView, knob, track));
            scrollView.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => FillTrackIfContentFits(scrollView, knob, track));
            scrollView.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => FillTrackIfContentFits(scrollView, knob, track));
        }

        // 収まらないときは、ScrollView 自身がつまみの大きさと位置を決めるので触らない
        private static void FillTrackIfContentFits(ScrollView scrollView, VisualElement knob, VisualElement track)
        {
            var isContentFitting = scrollView.contentContainer.layout.height <= scrollView.contentViewport.layout.height;
            if (!isContentFitting)
            {
                return;
            }

            // style の書き込みはレイアウトの変更を呼び、このコールバックにまた入るので、値が違うときだけ書く
            var trackHeight = track.resolvedStyle.height;
            var isAlreadyFilled = knob.style.visibility.value == Visibility.Visible
                && knob.style.top.value.value == 0f
                && knob.style.height.value.value == trackHeight;
            if (float.IsNaN(trackHeight) || isAlreadyFilled)
            {
                return;
            }

            knob.style.visibility = Visibility.Visible;
            knob.style.top = 0f;
            knob.style.height = trackHeight;
        }
    }
}
