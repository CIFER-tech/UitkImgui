using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class ColorPart : ValuePart<Color, string>
    {
        private readonly VisualElement swatch;
        private readonly FloatField[] channelFields;

        internal ColorPart(Bindable<string> label, Color initialValue) : base("Color", label, initialValue)
        {
            swatch = Root.Q("swatch");
            channelFields = new[]
            {
                Root.Q<FloatField>("r"),
                Root.Q<FloatField>("g"),
                Root.Q<FloatField>("b"),
                Root.Q<FloatField>("a"),
            };
            foreach (var field in channelFields)
            {
                field.AddManipulator(NumberDragManipulator.ForUnitRange(field));
                field.RegisterValueChangedCallback(_ => Value.Value = ReadChannels());
            }

            Value.Subscribe(ShowColor).AddTo(Disposables);
            BindCurrent(() => "#" + ColorUtility.ToHtmlStringRGBA(Value.Value), Value.AsUnitObservable());
        }

        private Color ReadChannels()
        {
            return new Color(channelFields[0].value, channelFields[1].value, channelFields[2].value, channelFields[3].value);
        }

        private void ShowColor(Color color)
        {
            swatch.style.backgroundColor = color;
            channelFields[0].SetValueWithoutNotify(color.r);
            channelFields[1].SetValueWithoutNotify(color.g);
            channelFields[2].SetValueWithoutNotify(color.b);
            channelFields[3].SetValueWithoutNotify(color.a);
        }
    }
}
