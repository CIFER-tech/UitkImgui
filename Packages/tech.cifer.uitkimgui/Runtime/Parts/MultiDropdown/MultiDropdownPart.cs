using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class MultiDropdownPart : ValuePart<IReadOnlyList<int>, IReadOnlyList<string>>
    {
        internal const string BackdropClass = "uitkimgui-backdrop";
        private const string NoneText = "-";
        private const long HeaderWatchIntervalMs = 50;

        private readonly VisualElement list;
        private readonly Button header;
        private VisualElement panelRoot;
        private VisualElement backdrop;
        private IVisualElementScheduledItem headerWatch;
        private Rect openedHeaderBounds;
        private bool isListOpen;

        public ReactiveProperty<IReadOnlyList<string>> Options { get; }

        internal MultiDropdownPart(Bindable<string> label, Bindable<IReadOnlyList<string>> options)
            : base("MultiDropdown", label, Array.Empty<int>())
        {
            list = Root.Q("list");
            list.style.display = DisplayStyle.None;
            header = Root.Q<Button>("header");
            header.clicked += ToggleList;

            Options = BindProperty(options);
            Options.Subscribe(names =>
                {
                    Rebuild(names);
                    // 選択肢が減ったとき、なくなった番号を選択から外す
                    Value.Value = OptionNames.Within(Value.Value, names.Count);
                })
                .AddTo(Disposables);
            Value.Subscribe(_ => ShowSelection()).AddTo(Disposables);
            BindCurrent(Value.CombineLatest(Options, (indices, names) => OptionNames.Pick(names, indices)));
            Current.Subscribe(names => header.text = names.Count > 0 ? string.Join(", ", names) : NoneText)
                .AddTo(Disposables);
            Disposable.Create(CloseList).AddTo(Disposables);

            // 開いた一覧は Root の外にあり、Visible と Interactable が掛かる対象から外れるので、閉じる
            Visible.CombineLatest(Interactable, (isVisible, isInteractable) => isVisible && isInteractable)
                .Subscribe(isAvailable =>
                {
                    if (!isAvailable)
                    {
                        CloseList();
                    }
                })
                .AddTo(Disposables);
        }

        internal void ToggleList()
        {
            if (isListOpen)
            {
                CloseList();
                return;
            }
            OpenList();
        }

        // 他のパーツを押し下げず、ScrollView にも切られないよう、窓の直下へ移して重ねる
        private void OpenList()
        {
            var host = FindOverlayHost();
            if (host == null)
            {
                return;
            }

            // 窓の外へ広がる一覧が、あとから置かれた別の窓に隠れないよう、窓ごと前へ出す
            host.BringToFront();
            var headerBounds = host.WorldToLocal(header.worldBound);
            // 絶対配置の座標は、枠の内側から測るので、枠の太さのぶんを引く
            list.style.left = headerBounds.x - host.resolvedStyle.borderLeftWidth;
            list.style.top = headerBounds.yMax - host.resolvedStyle.borderTopWidth;
            list.style.width = headerBounds.width;
            list.RemoveFromHierarchy();
            host.Add(list);
            list.style.display = DisplayStyle.Flex;
            isListOpen = true;
            ShowBackdrop(host);

            // 見出しの上のパーツの高さが変わると、見出しの親の中の位置は同じまま、画面の位置だけが動き、イベントが来ない。
            // 一覧だけが取り残されないよう、開いている間は、見出しの画面上の位置を確かめる
            openedHeaderBounds = header.worldBound;
            headerWatch = list.schedule.Execute(CloseIfHeaderMoved).Every(HeaderWatchIntervalMs);

            // 窓の外を押したときと、窓をスクロールしたときは、一覧だけが取り残されないよう閉じる
            panelRoot = host.panel?.visualTree;
            panelRoot?.RegisterCallback<PointerDownEvent>(OnPanelInput, TrickleDown.TrickleDown);
            panelRoot?.RegisterCallback<WheelEvent>(OnPanelInput, TrickleDown.TrickleDown);
        }

        // ドキュメントのルートは PickingMode.Ignore で、何もない背景を押しても PointerDown が来ない。
        // 押されるものを敷いて、パネルルートの OnPanelInput まで届かせる
        private void ShowBackdrop(VisualElement host)
        {
            backdrop = new VisualElement { pickingMode = PickingMode.Position };
            backdrop.AddToClassList(BackdropClass);
            // テーマの USS が届かないパネル直下にも敷くので、配置は USS でなくコードで指定する
            backdrop.style.position = Position.Absolute;
            backdrop.style.left = 0;
            backdrop.style.top = 0;
            backdrop.style.right = 0;
            backdrop.style.bottom = 0;

            // 窓がないときは、host が最上位で親を持たないので、host の中で一覧の直前に敷く
            if (host.parent == null)
            {
                host.Insert(host.IndexOf(list), backdrop);
                return;
            }
            host.parent.Insert(host.parent.IndexOf(host), backdrop);
        }

        // 窓の外 (上の帯など) にあるパーツでも開けるよう、窓がなければ、いちばん上の親へ重ねる
        private VisualElement FindOverlayHost()
        {
            VisualElement topmost = null;
            for (var ancestor = Root.parent; ancestor != null; ancestor = ancestor.parent)
            {
                if (ancestor.ClassListContains("uitkimgui-window"))
                {
                    return ancestor;
                }
                topmost = ancestor;
            }
            return topmost;
        }

        private void CloseList()
        {
            if (!isListOpen)
            {
                return;
            }

            isListOpen = false;
            headerWatch?.Pause();
            headerWatch = null;
            panelRoot?.UnregisterCallback<PointerDownEvent>(OnPanelInput, TrickleDown.TrickleDown);
            panelRoot?.UnregisterCallback<WheelEvent>(OnPanelInput, TrickleDown.TrickleDown);
            panelRoot = null;
            backdrop?.RemoveFromHierarchy();
            backdrop = null;
            list.style.display = DisplayStyle.None;
            list.RemoveFromHierarchy();
            Root.Add(list);
        }

        private void CloseIfHeaderMoved()
        {
            if (header.worldBound != openedHeaderBounds)
            {
                CloseList();
            }
        }

        private void OnPanelInput(EventBase inputEvent)
        {
            // ホイールは、見出しの上でも ScrollView を動かし、見出しだけが動いて一覧が取り残されるので、常に閉じる
            if (inputEvent is PointerDownEvent)
            {
                var target = inputEvent.target as VisualElement;
                var isInsideList = target == list || list.Contains(target);
                var isInsideHeader = target == header || header.Contains(target);
                // 見出しのボタンは、自分で開閉するので、ここでは閉じない
                if (isInsideList || isInsideHeader)
                {
                    return;
                }
            }
            CloseList();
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
