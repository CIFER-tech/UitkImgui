using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class MultiDropdownPart : ValuePart<IReadOnlyList<int>, IReadOnlyList<string>>
    {
        private const string NoneText = "-";

        private readonly VisualElement list;
        private readonly Button header;
        private readonly AnchoredOverlay listOverlay;
        private IReadOnlyList<int> replacingIndices;

        public UiValue<IReadOnlyList<string>> Options { get; }

        internal MultiDropdownPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options)
            : base("MultiDropdown", label, Array.Empty<int>())
        {
            list = Root.Q("list");
            header = Root.Q<Button>("header");
            listOverlay = new AnchoredOverlay(list, header, Root);
            header.clicked += ToggleList;

            Options = BindProperty(options);
            Disposables.Add(Options.Subscribe(names =>
            {
                Rebuild(names);
                var selectedIndices = replacingIndices ?? Value.Value;
                // Value の購読者が Options を変えても、ReplaceOptions の番号を使わないよう、通知の前に消す
                replacingIndices = null;
                // 選択肢が減ったとき、なくなった番号を選択から外す
                Value.Value = OptionNames.Within(selectedIndices, names.Count);
            }));
            Disposables.Add(Value.Subscribe(_ => ShowSelection()));
            BindCurrent(() => OptionNames.Pick(Options.Value, Value.Value));
            RefreshCurrentOn(Value);
            RefreshCurrentOn(Options);
            Disposables.Add(Current.Subscribe(names => header.text = names.Count > 0 ? string.Join(", ", names) : NoneText));
            Disposables.Add(new DisposableAction(listOverlay.Close));

            // 開いた一覧は Root の外にあり、IsVisible と IsInteractable が掛かる対象から外れるので、閉じる
            Disposables.Add(IsVisible.Subscribe(_ => CloseListIfUnavailable()));
            Disposables.Add(IsInteractable.Subscribe(_ => CloseListIfUnavailable()));
        }

        // 選択を names だけにする。選択肢にない名前は無視する
        public void Select(params string[] names)
        {
            var selectedIndices = new List<int>(names.Length);
            var isChanged = false;
            for (var i = 0; i < Options.Value.Count; i++)
            {
                var isSelected = Array.IndexOf(names, Options.Value[i]) >= 0;
                isChanged |= isSelected != OptionNames.Contains(Value.Value, i);
                if (isSelected)
                {
                    selectedIndices.Add(i);
                }
            }
            // 中身が同じでも、別のリストを入れると通知される
            if (isChanged)
            {
                Value.Value = selectedIndices;
            }
        }

        // Options と Value を別々に入れると、古い番号を新しい選択肢に当てた選択が、一度通知される
        public void ReplaceOptions(IReadOnlyList<string> options, IReadOnlyList<int> selectedIndices)
        {
            // 同じリストを渡されても通知されるよう、複製して入れる。複製の例外で番号が残らないよう、両方を先に作る
            var copiedOptions = new List<string>(options);
            replacingIndices = new List<int>(selectedIndices);
            Options.Value = copiedOptions;
        }

        internal void ToggleList()
        {
            listOverlay.Toggle();
        }

        private void CloseListIfUnavailable()
        {
            if (!IsVisible.Value || !IsInteractable.Value)
            {
                listOverlay.Close();
            }
        }

        private void Rebuild(IReadOnlyList<string> names)
        {
            list.Clear();
            for (var i = 0; i < names.Count; i++)
            {
                var index = i;
                var toggle = new Toggle(names[i]);
                toggle.RegisterValueChangedCallback(changeEvent =>
                {
                    var isSelected = OptionNames.Contains(Value.Value, index);
                    if (isSelected != changeEvent.newValue)
                    {
                        Value.Value = OptionNames.Toggled(Value.Value, index);
                    }
                });
                list.Add(toggle);
            }
            ShowSelection();
        }

        private void ShowSelection()
        {
            for (var i = 0; i < list.childCount; i++)
            {
                ((Toggle)list[i]).SetValueWithoutNotify(OptionNames.Contains(Value.Value, i));
            }
        }
    }
}
