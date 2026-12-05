using System.Collections.Generic;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public abstract class VectorPart<TVector> : ValuePart<TVector, string>
    {
        private readonly List<UiValue<string>> axisLabels = new();

        // 先頭から X、Y、Z、W の順
        public IReadOnlyList<UiValue<string>> AxisLabels => axisLabels;

        private protected VectorPart(string uxmlName, Bindable<string> label, TVector initialValue, Bindable<string>[] axisNames)
            : base(uxmlName, label, initialValue)
        {
            var axisFields = Root.Q("input").Query<FloatField>().ToList();
            for (var i = 0; i < axisFields.Count; i++)
            {
                var axisField = axisFields[i];
                axisField.AddManipulator(NumberDragManipulator.ForFloat(axisField));
                var axisLabel = BindProperty(axisNames[i]);
                Disposables.Add(axisLabel.Subscribe(text => axisField.label = text));
                axisLabels.Add(axisLabel);
            }
        }
    }
}
