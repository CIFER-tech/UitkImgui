using System;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public abstract class UIPart : IDisposable
    {
        public UiValue<string> Label { get; }
        public UiValue<bool> Visible { get; } = new(true);
        public UiValue<bool> Interactable { get; } = new(true);

        internal VisualElement Root { get; }

        private protected DisposableBag Disposables { get; } = new();

        private protected UIPart(string uxmlName, Bindable<string> label)
        {
            Root = PackageResources.InstantiateElement("Parts/" + uxmlName, "part");
            Disposables.Add(Visible);
            Disposables.Add(Interactable);

            Label = BindProperty(label);
            // 見出しを持たないパーツ (Separator など) は label 要素がない
            var labelElement = Root.Q<TextElement>("label");
            if (labelElement != null)
            {
                Disposables.Add(Label.Subscribe(text => labelElement.text = text));
            }
            Disposables.Add(Visible.Subscribe(isVisible => Root.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None));
            Disposables.Add(Interactable.Subscribe(Root.SetEnabled));
        }

        public void Dispose()
        {
            Disposables.Dispose();
            Root.RemoveFromHierarchy();
        }

        private protected UiValue<T> BindProperty<T>(Bindable<T> source)
        {
            var property = new UiValue<T>();
            Disposables.Add(source.Subscribe(value => property.Value = value));
            Disposables.Add(property);
            return property;
        }
    }
}
