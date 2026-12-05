using System.Collections.Generic;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class MultiTogglePart : CurrentPart<IReadOnlyList<string>>
    {
        private readonly VisualElement row;
        private readonly List<UiValue<bool>> values = new();
        private readonly SelectedNamesCache selectedNames = new();
        // 選択肢を作り直すたびに、古い Toggle への購読だけを捨てる
        private readonly DisposableBag itemSubscriptions = new();
        private bool isRebuilding;

        public UiValue<IReadOnlyList<string>> Options { get; }
        public IReadOnlyList<UiValue<bool>> Values => values;

        internal MultiTogglePart(Bindable<string> label, Bindable<IReadOnlyList<string>> options)
            : base("MultiToggle", label)
        {
            Disposables.Add(itemSubscriptions);
            Disposables.Add(new DisposableAction(DisposeValues));
            row = Root.Q("row");
            Options = BindProperty(options);
            Disposables.Add(Options.Subscribe(Rebuild));
        }

        private void Rebuild(IReadOnlyList<string> names)
        {
            isRebuilding = true;
            itemSubscriptions.Clear();
            row.Clear();
            while (values.Count > names.Count)
            {
                values[values.Count - 1].Dispose();
                values.RemoveAt(values.Count - 1);
            }
            while (values.Count < names.Count)
            {
                values.Add(new UiValue<bool>(false));
            }

            for (var i = 0; i < names.Count; i++)
            {
                AddToggle(names[i], values[i]);
            }
            // 項目ごとの購読が最初の値を流すたびに作り直さず、最後に 1 回だけ更新する
            isRebuilding = false;
            UpdateCurrent(names);
        }

        private void AddToggle(string name, UiValue<bool> value)
        {
            var toggle = new Toggle(name);
            toggle.AddToClassList("uitkimgui-part__row-toggle");
            toggle.RegisterValueChangedCallback(changeEvent => value.Value = changeEvent.newValue);
            itemSubscriptions.Add(value.Subscribe(isOn =>
            {
                toggle.SetValueWithoutNotify(isOn);
                if (!isRebuilding)
                {
                    UpdateCurrent(Options.Value);
                }
            }));
            row.Add(toggle);
        }

        private void DisposeValues()
        {
            foreach (var value in values)
            {
                value.Dispose();
            }
        }

        private void UpdateCurrent(IReadOnlyList<string> names)
        {
            var onIndices = new List<int>();
            var onNames = new List<string>();
            for (var i = 0; i < values.Count && i < names.Count; i++)
            {
                if (values[i].Value)
                {
                    onIndices.Add(i);
                    onNames.Add(names[i]);
                }
            }
            SetCurrent(selectedNames.KeepIfUnchanged(onIndices, onNames));
        }
    }
}
