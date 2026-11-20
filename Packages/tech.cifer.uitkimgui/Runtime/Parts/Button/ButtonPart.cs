using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class ButtonPart : CurrentPart<string>
    {
        private readonly Subject<Unit> clickSubject = new();

        public Observable<Unit> OnClick => clickSubject;

        internal ButtonPart(Bindable<string> label) : base("Button", label)
        {
            Disposables.Add(clickSubject);
            BindCurrent(Label);
            Root.Q<Button>("label").clicked += () => clickSubject.OnNext(Unit.Default);
        }
    }
}
