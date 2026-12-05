using System;
using System.Collections.Generic;

namespace UitkImgui
{
    internal static class OptionNames
    {
        internal static string At(IReadOnlyList<string> names, int index)
        {
            return index >= 0 && index < names.Count ? names[index] : string.Empty;
        }

        internal static bool Contains(IReadOnlyList<int> indices, int index)
        {
            for (var i = 0; i < indices.Count; i++)
            {
                if (indices[i] == index)
                {
                    return true;
                }
            }
            return false;
        }

        // 選択肢が空のあいだは、あとで選択肢が入ったときのために、番号を変えない
        internal static int Within(int index, int count)
        {
            // -1 は未選択として、そのまま許す
            return count > 0 ? Math.Max(Math.Min(index, count - 1), -1) : index;
        }

        // 範囲に収まっていれば同じリストを返し、Value へ書き戻しても通知が出ないようにする
        internal static IReadOnlyList<int> Within(IReadOnlyList<int> indices, int count)
        {
            // 選択肢が空のあいだは、あとで選択肢が入ったときのために、選択を消さない
            if (count == 0)
            {
                return indices;
            }

            var within = new List<int>(indices.Count);
            for (var i = 0; i < indices.Count; i++)
            {
                if (indices[i] >= 0 && indices[i] < count)
                {
                    within.Add(indices[i]);
                }
            }
            return within.Count == indices.Count ? indices : within;
        }

        internal static IReadOnlyList<string> Pick(IReadOnlyList<string> names, IReadOnlyList<int> indices)
        {
            var picked = new List<string>(indices.Count);
            for (var i = 0; i < indices.Count; i++)
            {
                // 選択肢が空のあいだも番号は残るので、空の名前が並ばないようにする
                if (indices[i] >= 0 && indices[i] < names.Count)
                {
                    picked.Add(names[indices[i]]);
                }
            }
            return picked;
        }

        // 重複がなければ同じリストを返し、Value へ書き戻しても通知が出ないようにする
        internal static IReadOnlyList<int> WithoutDuplicates(IReadOnlyList<int> indices)
        {
            var unique = new List<int>(indices.Count);
            for (var i = 0; i < indices.Count; i++)
            {
                if (!unique.Contains(indices[i]))
                {
                    unique.Add(indices[i]);
                }
            }
            return unique.Count == indices.Count ? indices : unique;
        }

        internal static IReadOnlyList<int> Toggled(IReadOnlyList<int> indices, int index)
        {
            var toggled = new List<int>(indices);
            if (!toggled.Remove(index))
            {
                toggled.Add(index);
                toggled.Sort();
            }
            return toggled;
        }
    }
}
