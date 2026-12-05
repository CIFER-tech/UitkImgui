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
        // 位置と大きさだけを保存した状態。否定形なのは、この項目がない保存ファイルで、開閉を戻すため
        public bool isVisibilityUndecided;
    }
}
