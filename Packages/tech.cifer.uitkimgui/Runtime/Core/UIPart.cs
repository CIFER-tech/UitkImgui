using System;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public abstract class UIPart : IDisposable
    {
        public ReactiveProperty<string> Label { get; }
        public ReactiveProperty<bool> Visible { get; } = new(true);
        public ReactiveProperty<bool> Interactable { get; } = new(true);

        internal VisualElement Root { get; }

        protected CompositeDisposable Disposables { get; } = new();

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
                Label.Subscribe(text => labelElement.text = text).AddTo(Disposables);
            }
            Visible.Subscribe(isVisible => Root.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None)
                .AddTo(Disposables);
            Interactable.Subscribe(isInteractable => Root.SetEnabled(isInteractable)).AddTo(Disposables);
        }

        public void Dispose()
        {
            Disposables.Dispose();
            Root.RemoveFromHierarchy();
        }

        protected ReactiveProperty<T> BindProperty<T>(Bindable<T> source)
        {
            var property = new ReactiveProperty<T>(default);
            source.AsObservable().Subscribe(value => property.Value = value).AddTo(Disposables);
            Disposables.Add(property);
            return property;
        }
    }
}
