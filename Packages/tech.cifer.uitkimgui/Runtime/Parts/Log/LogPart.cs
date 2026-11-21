using System;
using R3;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class LogPart : CurrentPart<string>
    {
        private readonly ScrollView scroll;
        private readonly Action scrollToBottom;
        private bool isScrollPending;

        public ReactiveProperty<int> MaxLines { get; }

        // 0 以下を指定されても、行が際限なく増えないよう 1 行は残す
        private int EffectiveMaxLines => Math.Max(MaxLines.Value, 1);

        internal LogPart(Bindable<int> maxLines) : base("Log", string.Empty)
        {
            scroll = Root.Q<ScrollView>("scroll");
            scrollToBottom = ScrollToBottom;
            MaxLines = BindProperty(maxLines);
            MaxLines.Subscribe(_ => TrimOldLines()).AddTo(Disposables);
            SetCurrent(string.Empty);
        }

        public void Add(string line)
        {
            // 行数が上限に達したら、いちばん古い Label を使い回して確保を避ける
            var lineCount = scroll.contentContainer.childCount;
            if (lineCount > 0 && lineCount >= EffectiveMaxLines)
            {
                var oldest = (Label)scroll.contentContainer[0];
                oldest.text = line;
                oldest.BringToFront();
            }
            else
            {
                var lineLabel = new Label(line);
                lineLabel.AddToClassList("uitkimgui-log__line");
                scroll.Add(lineLabel);
            }

            SetCurrent(line);
            // 1 フレームに何行足しても、スクロールの予約は 1 つにする
            if (!isScrollPending)
            {
                isScrollPending = true;
                scroll.schedule.Execute(scrollToBottom);
            }
        }

        private void ScrollToBottom()
        {
            isScrollPending = false;
            scroll.verticalScroller.value = scroll.verticalScroller.highValue;
        }

        private void TrimOldLines()
        {
            while (scroll.contentContainer.childCount > EffectiveMaxLines)
            {
                scroll.contentContainer.RemoveAt(0);
            }
        }
    }
}
