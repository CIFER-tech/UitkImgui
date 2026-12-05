using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal sealed class GenreTabs : IDisposable
    {
        private const string SelectedClass = "uitkimgui-tabs__genre--selected";
        private const string ShownClass = "uitkimgui-tabs__window-button--shown";
        private const float GenreButtonPadding = 8f;

        private readonly ScrollView genreColumn;
        private readonly VisualElement windowColumn;
        // 破棄の途中に同じ名前のジャンルが作り直されるので、名前ではなくインスタンスで引く
        private readonly Dictionary<UIGenre, Button> genreButtons = new();
        private readonly Dictionary<UIGenre, VisualElement> windowButtonLists = new();
        private readonly IDisposable scrollSizeSubscription;
        private UIGenre selectedGenre;
        private int nextSequence;

        internal VisualElement Root { get; }

        internal GenreTabs()
        {
            Root = PackageResources.InstantiateElement("Window/GenreTabs", "genre-tabs");
            // 帯と一覧の外側の空きが、ゲームへのクリックを遮らないようにする
            Root.pickingMode = PickingMode.Ignore;
            genreColumn = Root.Q<ScrollView>("genres");
            windowColumn = Root.Q("windows");
            windowColumn.style.display = DisplayStyle.None;
            scrollSizeSubscription = UI.MouseWheelScrollSize.Subscribe(scrollSize => genreColumn.mouseWheelScrollSize = scrollSize);
        }

        internal void Add(UIGenre genre)
        {
            var genreButton = CreateGenreButton(genre);
            genreColumn.Add(genreButton);
            SortByOrder(genreButton, genre.Order);
            genreButtons.Add(genre, genreButton);

            var windowButtonList = new VisualElement();
            windowButtonList.AddToClassList("uitkimgui-tabs__window-list");
            windowButtonList.style.display = DisplayStyle.None;
            windowColumn.Add(windowButtonList);
            windowButtonLists.Add(genre, windowButtonList);
            genre.Disposed += Remove;
        }

        internal void Add(UIGenre genre, UIWindow window)
        {
            var windowButton = new Button(() => window.IsVisible.Value = !window.IsVisible.Value) { text = window.WindowName };
            windowButton.AddToClassList("uitkimgui-tabs__window-button");
            windowButtonLists[genre].Add(windowButton);
            SortByOrder(windowButton, window.Order);

            window.IsVisible.Subscribe(isVisible => windowButton.EnableInClassList(ShownClass, isVisible));
            window.Disposed += _ => windowButton.RemoveFromHierarchy();
        }

        private void SortByOrder(VisualElement button, UiValue<sbyte> order)
        {
            var sequence = nextSequence++;
            order.Subscribe(value =>
            {
                button.userData = new TabSortKey(value, sequence);
                button.parent.Sort(CompareSortKeys);
            });
        }

        private static int CompareSortKeys(VisualElement left, VisualElement right)
        {
            return ((TabSortKey)left.userData).CompareTo((TabSortKey)right.userData);
        }

        private void Remove(UIGenre genre)
        {
            if (genre == selectedGenre)
            {
                ToggleSelection(genre);
            }
            genreButtons[genre].RemoveFromHierarchy();
            genreButtons.Remove(genre);
            windowButtonLists[genre].RemoveFromHierarchy();
            windowButtonLists.Remove(genre);
        }

        // UI Toolkit には縦書きがないので、横書きのラベルを 90 度回し、ボタンの高さを文字の長さに合わせる
        private Button CreateGenreButton(UIGenre genre)
        {
            var button = new Button(() => ToggleSelection(genre));
            button.AddToClassList("uitkimgui-tabs__genre");
            var label = new Label(genre.Name);
            label.AddToClassList("uitkimgui-tabs__genre-label");
            label.pickingMode = PickingMode.Ignore;
            // ボタンの幅は、ラベルのあとに決まることがあるので、両方の大きさの変化で合わせ直す
            label.RegisterCallback<GeometryChangedEvent>(_ => FitToLabel(button, label));
            button.RegisterCallback<GeometryChangedEvent>(_ => FitToLabel(button, label));
            button.Add(label);
            return button;
        }

        // 回す前の大きさで置かれるので、回した結果が、ボタンの中央に来るよう、位置を決める
        private static void FitToLabel(Button button, Label label)
        {
            var labelSize = label.layout.size;
            var buttonWidth = button.layout.width;
            if (float.IsNaN(labelSize.x) || float.IsNaN(buttonWidth) || labelSize.x <= 0f)
            {
                return;
            }

            var buttonHeight = labelSize.x + GenreButtonPadding * 2f;
            button.style.height = buttonHeight;
            label.style.left = (buttonWidth - labelSize.x) / 2f;
            label.style.top = (buttonHeight - labelSize.y) / 2f;
        }

        internal void ToggleSelection(UIGenre genre)
        {
            selectedGenre = genre == selectedGenre ? null : genre;
            foreach (var pair in genreButtons)
            {
                var isSelected = pair.Key == selectedGenre;
                pair.Value.EnableInClassList(SelectedClass, isSelected);
                windowButtonLists[pair.Key].style.display = isSelected ? DisplayStyle.Flex : DisplayStyle.None;
            }
            windowColumn.style.display = selectedGenre != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Dispose()
        {
            scrollSizeSubscription.Dispose();
        }
    }
}
