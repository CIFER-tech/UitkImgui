using System;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class LogPart : CurrentPart<string>
    {
        private const int NoScrollRequest = int.MinValue / 2;

        private readonly ScrollView scroll;
        private int scrollRequestedFrame = NoScrollRequest;

        public ReactiveProperty<int> MaxLines { get; }

        // 0 以下を指定されても、行が際限なく増えないよう 1 行は残す
        private int EffectiveMaxLines => Math.Max(MaxLines.Value, 1);

        internal LogPart(Bindable<int> maxLines) : base("Log", string.Empty)
        {
            scroll = Root.Q<ScrollView>("scroll");
            // 行を足したあとのレイアウトで最大値が決まるので、その時点でスクロールする
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => ScrollToBottomIfRequested());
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
                // 行の高さが同じなら、中身の大きさが変わらず、レイアウトのイベントが出ない
                ScrollToBottom();
            }
            else
            {
                var lineLabel = new Label(line);
                lineLabel.AddToClassList("uitkimgui-log__line");
                scroll.Add(lineLabel);
            }

            SetCurrent(line);
            scrollRequestedFrame = Time.frameCount;
        }

        private void ScrollToBottomIfRequested()
        {
            // 行を足したフレームのレイアウトだけが対象。あとの無関係なレイアウトで、読み返している位置を動かさない
            if (Time.frameCount - scrollRequestedFrame > 1)
            {
                return;
            }
            scrollRequestedFrame = NoScrollRequest;
            ScrollToBottom();
        }

        private void ScrollToBottom()
        {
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
