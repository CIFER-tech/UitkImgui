using System.Collections.Generic;
using System.Linq;

namespace UitkImgui
{
    // Current は参照で比べて通知するので、番号も名前も変わらないときは、直前のリストを返す。
    // 同じ名前の選択肢があるので、名前だけでは比べない
    internal sealed class SelectedNamesCache
    {
        // 渡されたリストは利用側があとで書き換えられるので、複製して持つ
        private readonly List<int> lastIndices = new();
        private IReadOnlyList<string> lastNames;

        internal IReadOnlyList<string> KeepIfUnchanged(IReadOnlyList<int> indices, IReadOnlyList<string> names)
        {
            if (lastNames != null && lastIndices.SequenceEqual(indices) && lastNames.SequenceEqual(names))
            {
                return lastNames;
            }
            lastIndices.Clear();
            lastIndices.AddRange(indices);
            lastNames = names;
            return names;
        }
    }
}
