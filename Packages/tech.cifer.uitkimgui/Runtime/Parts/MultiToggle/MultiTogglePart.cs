using System.Collections.Generic;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class MultiTogglePart : CurrentPart<IReadOnlyList<string>>
    {
        private readonly VisualElement row;
        private readonly List<ReactiveProperty<bool>> values = new();
        // 選択肢を作り直すたびに、古い Toggle への購読だけを捨てる
        private readonly CompositeDisposable itemSubscriptions = new();

        public ReactiveProperty<IReadOnlyList<string>> Options { get; }
        public IReadOnlyList<ReactiveProperty<bool>> Values => values;

        internal MultiTogglePart(Bindable<string> label, Bindable<IReadOnlyList<string>> options)
            : base("MultiToggle", label)
        {
            Disposables.Add(itemSubscriptions);
            row = Root.Q("row");
            Options = BindProperty(options);
            Options.Subscribe(Rebuild).AddTo(Disposables);
        }

        private void Rebuild(IReadOnlyList<string> names)
        {
            itemSubscriptions.Clear();
            row.Clear();
            while (values.Count > names.Count)
            {
                values[values.Count - 1].Dispose();
                values.RemoveAt(values.Count - 1);
            }
            while (values.Count < names.Count)
            {
                values.Add(new ReactiveProperty<bool>(false));
            }

            for (var i = 0; i < names.Count; i++)
            {
                AddToggle(names[i], values[i]);
            }
            UpdateCurrent(names);
        }

        private void AddToggle(string name, ReactiveProperty<bool> value)
        {
            var toggle = new Toggle(name);
            toggle.AddToClassList("uitkimgui-part__row-toggle");
            toggle.RegisterValueChangedCallback(changeEvent => value.Value = changeEvent.newValue);
            value.Subscribe(isOn =>
                {
                    toggle.SetValueWithoutNotify(isOn);
                    UpdateCurrent(Options.Value);
                })
                .AddTo(itemSubscriptions);
            row.Add(toggle);
        }

        private void UpdateCurrent(IReadOnlyList<string> names)
        {
            var onNames = new List<string>();
            for (var i = 0; i < values.Count && i < names.Count; i++)
            {
                if (values[i].Value)
                {
                    onNames.Add(names[i]);
                }
            }
            SetCurrent(onNames);
        }
    }
}
