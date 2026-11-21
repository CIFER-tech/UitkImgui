using System.Collections.Generic;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    internal sealed class GenreTabs
    {
        private const string SelectedClass = "uitkimgui-tabs__genre--selected";
        private const string ShownClass = "uitkimgui-tabs__window-button--shown";

        private readonly VisualElement genreColumn;
        private readonly VisualElement windowColumn;
        private readonly Dictionary<string, Button> genreButtons = new();
        private readonly Dictionary<string, VisualElement> windowButtonLists = new();
        private string selectedGenreName;

        internal VisualElement Root { get; }

        internal GenreTabs()
        {
            Root = PackageResources.InstantiateElement("Window/GenreTabs", "genre-tabs");
            genreColumn = Root.Q("genres");
            windowColumn = Root.Q("windows");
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
                _ => windowButton.RemoveFromHierarchy());
        }

        private VisualElement AddGenre(string genreName)
        {
            var genreButton = new Button(() => Select(genreName)) { text = genreName };
            genreButton.AddToClassList("uitkimgui-tabs__genre");
            genreColumn.Add(genreButton);
            genreButtons.Add(genreName, genreButton);

            var windowButtonList = new VisualElement();
            windowButtonList.AddToClassList("uitkimgui-tabs__window-list");
            windowColumn.Add(windowButtonList);
            windowButtonLists.Add(genreName, windowButtonList);

            if (selectedGenreName == null)
            {
                Select(genreName);
            }
            else
            {
                windowButtonList.style.display = DisplayStyle.None;
            }
            return windowButtonList;
        }

        private void Select(string genreName)
        {
            selectedGenreName = genreName;
            foreach (var pair in genreButtons)
            {
                var isSelected = pair.Key == genreName;
                pair.Value.EnableInClassList(SelectedClass, isSelected);
                windowButtonLists[pair.Key].style.display = isSelected ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
