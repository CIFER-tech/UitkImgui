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
            slider.RegisterCallback<GeometryChangedEvent>(_ => ShowIfHidden(slider));
            knob.RegisterCallback<GeometryChangedEvent>(_ => ShowIfHidden(slider));
            scrollView.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => ShowIfHidden(slider));
        }

        private static void ShowIfHidden(Slider slider)
        {
            var knob = slider.Q(className: KnobClassName);
            if (knob.style.visibility.value != Visibility.Hidden)
            {
                return;
            }

            knob.style.visibility = Visibility.Visible;
            knob.style.top = 0f;
            knob.style.height = slider.Q(className: TrackClassName).resolvedStyle.height;
        }
    }
}
