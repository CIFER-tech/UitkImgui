using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class MultiDropdownPart : ValuePart<IReadOnlyList<int>, IReadOnlyList<string>>
    {
        private const string NoneText = "-";

        private readonly VisualElement list;
        private readonly Button header;
        private readonly AnchoredOverlay listOverlay;
        private readonly SelectedNamesCache selectedNames = new();
        private IReadOnlyList<int> replacingIndices;

        public UiValue<IReadOnlyList<string>> Options { get; }

        internal MultiDropdownPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options)
            : base("MultiDropdown", label, Array.Empty<int>())
        {
            list = Root.Q("list");
            header = Root.Q<Button>("header");
            listOverlay = new AnchoredOverlay(list, header, Root);
            header.clicked += ToggleList;

            // 重複した番号が残ると、1 回のクリックでは外れない。最初に購読して、利用側には重複のない値だけを届ける
            Disposables.Add(Value.Subscribe(indices => Value.Value = OptionNames.WithoutDuplicates(indices)));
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
            BindCurrent(() => selectedNames.KeepIfUnchanged(Value.Value, OptionNames.Pick(Options.Value, Value.Value)));
            RefreshCurrentOn(Value);
            RefreshCurrentOn(Options);
            Disposables.Add(Current.Subscribe(names => header.text = names.Count > 0 ? string.Join(", ", names) : NoneText));
            Disposables.Add(new DisposableAction(listOverlay.Close));

            // 開いた一覧は Root の外にあり、IsVisible と IsInteractable が掛かる対象から外れるので、閉じる
            Disposables.Add(IsVisible.Subscribe(_ => CloseListIfUnavailable()));
            Disposables.Add(IsInteractable.Subscribe(_ => CloseListIfUnavailable()));
        }

        public void Select(params string[] names)
        {
            Select((IReadOnlyList<string>)names);
        }

        public void Select(IReadOnlyList<string> names)
        {
            var selectedIndices = new List<int>(names.Count);
            for (var i = 0; i < Options.Value.Count; i++)
            {
                if (names.Contains(Options.Value[i]))
                {
                    selectedIndices.Add(i);
                }
            }
            // 中身が同じでも、別のリストを入れると通知される
            if (!selectedIndices.SequenceEqual(Value.Value))
            {
                Value.Value = selectedIndices;
            }
        }

        // Options と Value を別々に入れると、古い番号を新しい選択肢に当てた選択が、一度通知される
        public void ReplaceOptions(IReadOnlyList<string> options, IReadOnlyList<int> selectedIndices)
        {
            // 同じリストを渡されても通知されるよう、複製して入れる。複製の例外で番号が残らないよう、両方を先に作る
            var copiedOptions = new List<string>(options);
            // 重複した番号が残ると、1 回のクリックでは外れない
            // 範囲の外の番号を残して比べると、同じ選択でも違うと判定される
            var sortedIndices = OptionNames.Within(selectedIndices.Distinct().OrderBy(index => index).ToList(), copiedOptions.Count);
            // 同じ選択でも別のリストを入れると通知され、Value の購読から呼ぶと止まらない
            replacingIndices = sortedIndices.SequenceEqual(Value.Value) ? Value.Value : sortedIndices;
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
