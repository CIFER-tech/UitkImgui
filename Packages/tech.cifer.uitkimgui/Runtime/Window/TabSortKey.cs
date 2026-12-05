using System;

namespace UitkImgui
{
    internal readonly struct TabSortKey : IComparable<TabSortKey>
    {
        private readonly sbyte order;
        private readonly int sequence;

        internal TabSortKey(sbyte order, int sequence)
        {
            this.order = order;
            this.sequence = sequence;
        }

        // VisualElement.Sort は安定でないので、同じ order は生成順まで比べる
        public int CompareTo(TabSortKey other)
        {
            var orderComparison = order.CompareTo(other.order);
            return orderComparison != 0 ? orderComparison : sequence.CompareTo(other.sequence);
        }
    }
}
