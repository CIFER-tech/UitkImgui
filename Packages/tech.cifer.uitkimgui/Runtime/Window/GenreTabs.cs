using System.Collections.Generic;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal sealed class GenreTabs
    {
        private const string SelectedClass = "uitkimgui-tabs__genre--selected";
        private const string ShownClass = "uitkimgui-tabs__window-button--shown";
        private const float GenreButtonPadding = 8f;

        private readonly ScrollView genreColumn;
        private readonly VisualElement windowColumn;
        private readonly Dictionary<string, Button> genreButtons = new();
        private readonly Dictionary<string, VisualElement> windowButtonLists = new();
        private string selectedGenreName;
        private bool hasAddedGenre;

        internal VisualElement Root { get; }

        internal GenreTabs()
        {
            Root = PackageResources.InstantiateElement("Window/GenreTabs", "genre-tabs");
            // 帯と一覧の外側の空きが、ゲームへのクリックを遮らないようにする
            Root.pickingMode = PickingMode.Ignore;
            genreColumn = Root.Q<ScrollView>("genres");
            windowColumn = Root.Q("windows");
            windowColumn.style.display = DisplayStyle.None;
        }

        internal void Add(UIWindow window)
        {
            if (!windowButtonLists.TryGetValue(window.GenreName, out var windowButtonList))
            {
                windowButtonList = AddGenre(window.GenreName);
            }

            var windowButton = new Button(() => window.IsVisible.Value = !window.IsVisible.Value) { text = window.WindowName };
            windowButton.AddToClassList("uitkimgui-tabs__window-button");
            windowButtonList.Add(windowButton);

            // window が破棄されると IsVisible が完了するので、そのとき購読を終え、タブのボタンも外す
            window.IsVisible.Subscribe(
                isVisible => windowButton.EnableInClassList(ShownClass, isVisible),
                _ =>
                {
                    windowButton.RemoveFromHierarchy();
                    if (windowButtonList.childCount == 0)
                    {
                        RemoveGenre(window.GenreName);
                    }
                });
        }

        private VisualElement AddGenre(string genreName)
        {
            var genreButton = CreateGenreButton(genreName);
            genreColumn.Add(genreButton);
            genreButtons.Add(genreName, genreButton);

            var windowButtonList = new VisualElement();
            windowButtonList.AddToClassList("uitkimgui-tabs__window-list");
            windowButtonList.style.display = DisplayStyle.None;
            windowColumn.Add(windowButtonList);
            windowButtonLists.Add(genreName, windowButtonList);

            // 作り直しでジャンルがなくなったあとは、利用者が閉じた一覧を勝手に開かないよう、自動では選ばない
            if (!hasAddedGenre)
            {
                hasAddedGenre = true;
                ToggleSelection(genreName);
            }
            return windowButtonList;
        }

        private void RemoveGenre(string genreName)
        {
            if (genreName == selectedGenreName)
            {
                ToggleSelection(genreName);
            }
            genreButtons[genreName].RemoveFromHierarchy();
            genreButtons.Remove(genreName);
            windowButtonLists[genreName].RemoveFromHierarchy();
            windowButtonLists.Remove(genreName);
        }

        // UI Toolkit には縦書きがないので、横書きのラベルを 90 度回し、ボタンの高さを文字の長さに合わせる
        private Button CreateGenreButton(string genreName)
        {
            var button = new Button(() => ToggleSelection(genreName));
            button.AddToClassList("uitkimgui-tabs__genre");
            var label = new Label(genreName);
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

        private void ToggleSelection(string genreName)
        {
            selectedGenreName = genreName == selectedGenreName ? null : genreName;
            foreach (var pair in genreButtons)
            {
                var isSelected = pair.Key == selectedGenreName;
                pair.Value.EnableInClassList(SelectedClass, isSelected);
                windowButtonLists[pair.Key].style.display = isSelected ? DisplayStyle.Flex : DisplayStyle.None;
            }
            windowColumn.style.display = selectedGenreName != null ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
