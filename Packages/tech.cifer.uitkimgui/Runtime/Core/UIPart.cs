using System;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public abstract class UIPart : IDisposable
    {
        public UiValue<string> Label { get; }
        public UiValue<bool> IsVisible { get; } = new(true);
        public UiValue<bool> IsInteractable { get; } = new(true);

        internal VisualElement Root { get; }

        private protected DisposableBag Disposables { get; } = new();

        private protected UIPart(string uxmlName, Bindable<string> label)
        {
            Root = PackageResources.InstantiateElement("Parts/" + uxmlName, "part");
            Disposables.Add(IsVisible);
            Disposables.Add(IsInteractable);

            Label = BindProperty(label);
            // 見出しを持たないパーツ (Separator など) は label 要素がない
            var labelElement = Root.Q<TextElement>("label");
            if (labelElement != null)
            {
                Disposables.Add(Label.Subscribe(text => labelElement.text = text));
            }
            Disposables.Add(IsVisible.Subscribe(isVisible => Root.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None));
            Disposables.Add(IsInteractable.Subscribe(Root.SetEnabled));
        }

        public void Dispose()
        {
            Disposables.Dispose();
            Root.RemoveFromHierarchy();
        }

        // 破棄済みの置き場所が受け取れなかったときに使う。呼び出し側は例外で作ったばかりのパーツを受け取れないので、破棄して購読を残さない。
        // どこかに置かれたパーツは、置き場所の持ち物なので、残す
        internal void DisposeIfUnplaced()
        {
            if (Root.parent == null)
            {
                Dispose();
            }
        }

        internal void ThrowIfNotPlaceable()
        {
            // 破棄したパーツを置くと、反応しないまま表示される
            if (Disposables.IsDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }
            // 元の置き場所の一覧に残ったまま移すと、元の置き場所を破棄したとき、移したパーツも破棄される
            if (Root.parent != null)
            {
                throw new InvalidOperationException("パーツは、すでに置かれている");
            }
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
