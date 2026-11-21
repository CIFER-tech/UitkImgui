using System;
using System.Collections.Generic;

namespace UitkImgui
{
    [Serializable]
    internal sealed class WindowStateFile
    {
        public List<WindowState> windows = new();
    }
}
