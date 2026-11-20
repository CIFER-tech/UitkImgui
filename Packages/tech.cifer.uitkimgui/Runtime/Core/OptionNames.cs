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

        internal static IReadOnlyList<string> Pick(IReadOnlyList<string> names, IReadOnlyList<int> indices)
        {
            var picked = new List<string>(indices.Count);
            for (var i = 0; i < indices.Count; i++)
            {
                picked.Add(At(names, indices[i]));
            }
            return picked;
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
