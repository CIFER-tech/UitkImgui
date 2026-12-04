using System;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class LogPart : CurrentPart<string>
    {
        private readonly ScrollView scroll;
        private bool isScrollPending;

        public ReactiveProperty<int> MaxLines { get; }

        // 0 以下を指定されても、行が際限なく増えないよう 1 行は残す
        private int EffectiveMaxLines => Math.Max(MaxLines.Value, 1);

        internal LogPart(Bindable<int> maxLines) : base("Log", string.Empty)
        {
            scroll = Root.Q<ScrollView>("scroll");
            ScrollerKnob.KeepVisible(scroll);
            UI.MouseWheelScrollSize.Subscribe(scrollSize => scroll.mouseWheelScrollSize = scrollSize).AddTo(Disposables);
            // 行を足したあとのレイアウトで最大値が決まるので、その時点でスクロールする
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => ScrollToBottomIfPending());
            MaxLines = BindProperty(maxLines);
            MaxLines.Subscribe(_ => TrimOldLines()).AddTo(Disposables);
            SetCurrent(string.Empty);
        }

        public void Add(string line)
        {
            // 末尾を見ているときだけ追従し、読み返している位置は動かさない
            var wasAtBottom = IsAtBottom();

            // 行数が上限に達したら、いちばん古い Label を使い回して確保を避ける
            var lineCount = scroll.contentContainer.childCount;
            var isReusingLabel = lineCount > 0 && lineCount >= EffectiveMaxLines;
            if (isReusingLabel)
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
            if (!wasAtBottom)
            {
                return;
            }
            // 行の高さが同じなら中身の大きさが変わらず、レイアウトのイベントが出ないので、使い回すときは直ちに動かす。
            // ウィンドウが閉じているあいだは、レイアウトが走らないので、開いたときまで予約を残す
            isScrollPending = true;
            if (isReusingLabel)
            {
                ScrollToBottomIfPending();
            }
        }

        private bool IsAtBottom()
        {
            var bottomOffset = BottomOffset();
            // レイアウト前は高さが NaN で、スクロールするものがないので、末尾にいるものとして扱う
            return float.IsNaN(bottomOffset) || scroll.scrollOffset.y >= bottomOffset - 1f;
        }

        private void ScrollToBottomIfPending()
        {
            if (!isScrollPending)
            {
                return;
            }
            var bottomOffset = BottomOffset();
            if (float.IsNaN(bottomOffset))
            {
                // レイアウトが済むまで予約を残し、次の GeometryChangedEvent でやり直す
                return;
            }
            isScrollPending = false;
            // ScrollView が highValue を更新するのは、この処理のあと。先に広げないと、古い highValue で止められる。
            // ScrollView の内部の順序に頼るので、Unity が変わったときは、PlayMode のテストで確かめる (6000.6.9f1 で確認)
            scroll.verticalScroller.highValue = bottomOffset;
            scroll.scrollOffset = new Vector2(0f, bottomOffset);
        }

        // highValue は、レイアウト直後だと、古い中身の高さのまま。高さから直接求める
        private float BottomOffset()
        {
            var viewportHeight = scroll.contentViewport.layout.height;
            // 閉じた窓や、まだ大きさのない状態では、高さが 0 や NaN。このときの値でスクロールせず、レイアウトを待つ
            if (float.IsNaN(viewportHeight) || viewportHeight <= 0f)
            {
                return float.NaN;
            }
            var overflowHeight = scroll.contentContainer.layout.height - viewportHeight;
            return float.IsNaN(overflowHeight) ? float.NaN : Mathf.Max(0f, overflowHeight);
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
