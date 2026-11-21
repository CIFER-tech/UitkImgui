using System;

namespace UitkImgui
{
    [Serializable]
    internal sealed class WindowState
    {
        public string key;
        public float x;
        public float y;
        public float width;
        public float height;
        public bool isVisible;
    }
}
