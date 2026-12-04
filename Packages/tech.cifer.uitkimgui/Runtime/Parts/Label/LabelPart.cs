using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class LabelPart : CurrentPart<string>
    {
        // null のときは、スタイルシートの色を使う
        public ReactiveProperty<Color?> TextColor { get; } = new(null);

        internal LabelPart(Bindable<string> text) : base("Label", text)
        {
            BindCurrent(Label);
            Disposables.Add(TextColor);

            var labelElement = Root.Q<TextElement>("label");
            TextColor.Subscribe(color =>
                {
                    labelElement.style.color = color.HasValue ? new StyleColor(color.Value) : new StyleColor(StyleKeyword.Null);
                })
                .AddTo(Disposables);
        }
    }
}
