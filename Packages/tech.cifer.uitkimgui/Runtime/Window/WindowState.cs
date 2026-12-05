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
        // true なら開閉を戻さない。この項目がない保存ファイルは false になり、開閉も戻る
        public bool hasOnlyBounds;
    }
}
