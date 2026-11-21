using System.Collections.Generic;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public abstract class VectorPart<TVector> : ValuePart<TVector, string>
    {
        private readonly List<ReactiveProperty<string>> axisLabels = new();

        // 先頭から X、Y、Z、W の順
        public IReadOnlyList<ReactiveProperty<string>> AxisLabels => axisLabels;

        private protected VectorPart(string uxmlName, Bindable<string> label, TVector initialValue, Bindable<string>[] axisNames)
            : base(uxmlName, label, initialValue)
        {
            var axisFields = Root.Q("input").Query<FloatField>().ToList();
            for (var i = 0; i < axisFields.Count; i++)
            {
                var axisField = axisFields[i];
                axisField.AddManipulator(NumberDragManipulator.ForFloat(axisField));
                var axisLabel = BindProperty(axisNames[i]);
                axisLabel.Subscribe(text => axisField.label = text).AddTo(Disposables);
                axisLabels.Add(axisLabel);
            }
        }
    }
}
