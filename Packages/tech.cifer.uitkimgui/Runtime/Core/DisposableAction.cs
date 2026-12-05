using System;

namespace UitkImgui
{
    internal sealed class DisposableAction : IDisposable
    {
        private Action action;

        internal DisposableAction(Action action)
        {
            this.action = action;
        }

        public void Dispose()
        {
            action?.Invoke();
            action = null;
        }
    }
}
