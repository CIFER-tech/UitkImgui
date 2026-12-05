using System.Collections.Generic;
using UnityEngine;

namespace UitkImgui.R3
{
    // 同じ名前の本体の Add 系を呼ぶときは、型名を付ける。付けないと、このクラスのメソッドが先に選ばれ、自分を呼び続ける
    public static class ReactivePartExtensions
    {
        public static AnimationCurvePart AddAnimationCurve(
            this IPartContainer container,
            ReactiveBindable<string> label,
            AnimationCurve initialCurve = null)
        {
            return AnimationCurvePartExtensions.AddAnimationCurve(container, label.Source, initialCurve);
        }

        public static ButtonRowPart AddButtonRow(this IPartContainer container, ReactiveBindable<IReadOnlyList<string>> names)
        {
            return ButtonRowPartExtensions.AddButtonRow(container, names.Source);
        }

        public static ButtonPart AddButton(this IPartContainer container, ReactiveBindable<string> label)
        {
            return ButtonPartExtensions.AddButton(container, label.Source);
        }

        public static ColorPart AddColor(this IPartContainer container, ReactiveBindable<string> label)
        {
            return ColorPartExtensions.AddColor(container, label.Source);
        }

        public static ColorPart AddColor(this IPartContainer container, ReactiveBindable<string> label, Color initialValue)
        {
            return ColorPartExtensions.AddColor(container, label.Source, initialValue);
        }

        public static DropdownPart AddDropdown(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<IReadOnlyList<string>> options,
            int initialIndex = 0)
        {
            return DropdownPartExtensions.AddDropdown(container, label.Source, options.Source, initialIndex);
        }

        public static FloatFieldPart AddFloatField(
            this IPartContainer container,
            ReactiveBindable<string> label,
            float initialValue = 0f)
        {
            return FloatFieldPartExtensions.AddFloatField(container, label.Source, initialValue);
        }

        public static FoldoutPart AddFoldout(
            this IPartContainer container,
            ReactiveBindable<string> label,
            bool isExpanded = true)
        {
            return FoldoutPartExtensions.AddFoldout(container, label.Source, isExpanded);
        }

        public static HeaderPart AddHeader(this IPartContainer container, ReactiveBindable<string> text)
        {
            return HeaderPartExtensions.AddHeader(container, text.Source);
        }

        public static ImagePart AddImage(
            this IPartContainer container,
            ReactiveBindable<string> label,
            Texture initialTexture = null)
        {
            return ImagePartExtensions.AddImage(container, label.Source, initialTexture);
        }

        public static IntFieldPart AddIntField(
            this IPartContainer container,
            ReactiveBindable<string> label,
            int initialValue = 0)
        {
            return IntFieldPartExtensions.AddIntField(container, label.Source, initialValue);
        }

        public static IntRangeSliderPart AddIntRangeSlider(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<int> min,
            ReactiveBindable<int> max,
            Vector2Int initialValue)
        {
            return IntRangeSliderPartExtensions.AddIntRangeSlider(container, label.Source, min.Source, max.Source, initialValue);
        }

        public static IntSliderPart AddIntSlider(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<int> min,
            ReactiveBindable<int> max,
            int initialValue)
        {
            return IntSliderPartExtensions.AddIntSlider(container, label.Source, min.Source, max.Source, initialValue);
        }

        public static LabelPart AddLabel(this IPartContainer container, ReactiveBindable<string> text)
        {
            return LabelPartExtensions.AddLabel(container, text.Source);
        }

        public static LogPart AddLog(this IPartContainer container, ReactiveBindable<int> maxLines)
        {
            return LogPartExtensions.AddLog(container, maxLines.Source);
        }

        public static MultiDropdownPart AddMultiDropdown(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<IReadOnlyList<string>> options)
        {
            return MultiDropdownPartExtensions.AddMultiDropdown(container, label.Source, options.Source);
        }

        public static MultiSelectButtonsPart AddMultiSelectButtons(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<IReadOnlyList<string>> names)
        {
            return MultiSelectButtonsPartExtensions.AddMultiSelectButtons(container, label.Source, names.Source);
        }

        public static MultiTogglePart AddMultiToggle(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<IReadOnlyList<string>> names)
        {
            return MultiTogglePartExtensions.AddMultiToggle(container, label.Source, names.Source);
        }

        public static ProgressBarPart AddProgressBar(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<float> min,
            ReactiveBindable<float> max,
            float initialValue = 0f)
        {
            return ProgressBarPartExtensions.AddProgressBar(container, label.Source, min.Source, max.Source, initialValue);
        }

        public static RadioPart AddRadio(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<IReadOnlyList<string>> names,
            int initialIndex = 0)
        {
            return RadioPartExtensions.AddRadio(container, label.Source, names.Source, initialIndex);
        }

        public static RangeSliderPart AddRangeSlider(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<float> min,
            ReactiveBindable<float> max,
            Vector2 initialValue)
        {
            return RangeSliderPartExtensions.AddRangeSlider(container, label.Source, min.Source, max.Source, initialValue);
        }

        public static SelectButtonsPart AddSelectButtons(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<IReadOnlyList<string>> names,
            int initialIndex = 0)
        {
            return SelectButtonsPartExtensions.AddSelectButtons(container, label.Source, names.Source, initialIndex);
        }

        public static SliderPart AddSlider(
            this IPartContainer container,
            ReactiveBindable<string> label,
            ReactiveBindable<float> min,
            ReactiveBindable<float> max,
            float initialValue)
        {
            return SliderPartExtensions.AddSlider(container, label.Source, min.Source, max.Source, initialValue);
        }

        public static SpacePart AddSpace(this IPartContainer container, ReactiveBindable<float> height)
        {
            return SpacePartExtensions.AddSpace(container, height.Source);
        }

        public static TextFieldPart AddTextField(
            this IPartContainer container,
            ReactiveBindable<string> label,
            string initialValue = "")
        {
            return TextFieldPartExtensions.AddTextField(container, label.Source, initialValue);
        }

        public static TogglePart AddToggle(
            this IPartContainer container,
            ReactiveBindable<string> label,
            bool initialValue = false)
        {
            return TogglePartExtensions.AddToggle(container, label.Source, initialValue);
        }

        public static TransportPart AddTransport(
            this IPartContainer container,
            ReactiveBindable<float> duration,
            ReactiveBindable<float> frameRate,
            float initialTime = 0f)
        {
            return TransportPartExtensions.AddTransport(container, duration.Source, frameRate.Source, initialTime);
        }

        public static Vector2Part AddVector2(
            this IPartContainer container,
            ReactiveBindable<string> label,
            Vector2 initialValue = default)
        {
            return Vector2PartExtensions.AddVector2(container, label.Source, initialValue);
        }

        public static Vector2Part AddVector2(
            this IPartContainer container,
            ReactiveBindable<string> label,
            Vector2 initialValue,
            ReactiveBindable<string> labelX,
            ReactiveBindable<string> labelY)
        {
            return Vector2PartExtensions.AddVector2(container, label.Source, initialValue, labelX.Source, labelY.Source);
        }

        public static Vector3Part AddVector3(
            this IPartContainer container,
            ReactiveBindable<string> label,
            Vector3 initialValue = default)
        {
            return Vector3PartExtensions.AddVector3(container, label.Source, initialValue);
        }

        public static Vector3Part AddVector3(
            this IPartContainer container,
            ReactiveBindable<string> label,
            Vector3 initialValue,
            ReactiveBindable<string> labelX,
            ReactiveBindable<string> labelY,
            ReactiveBindable<string> labelZ)
        {
            return Vector3PartExtensions.AddVector3(container, label.Source, initialValue, labelX.Source, labelY.Source, labelZ.Source);
        }

        public static Vector4Part AddVector4(
            this IPartContainer container,
            ReactiveBindable<string> label,
            Vector4 initialValue = default)
        {
            return Vector4PartExtensions.AddVector4(container, label.Source, initialValue);
        }

        public static Vector4Part AddVector4(
            this IPartContainer container,
            ReactiveBindable<string> label,
            Vector4 initialValue,
            ReactiveBindable<string> labelX,
            ReactiveBindable<string> labelY,
            ReactiveBindable<string> labelZ,
            ReactiveBindable<string> labelW)
        {
            return Vector4PartExtensions.AddVector4(container, label.Source, initialValue, labelX.Source, labelY.Source, labelZ.Source, labelW.Source);
        }
    }
}
