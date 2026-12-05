using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class StatusBar : IPartContainer, IDisposable
    {
        private const float FpsWindowSeconds = 0.5f;

        private readonly List<UIPart> parts = new();
        private bool isDisposed;
        private long lastClockSecond = -1;
        private long lastUptimeSecond = -1;
        private int frameCount;
        private float fpsElapsedSeconds;

        public LabelPart Clock { get; }
        public LabelPart Uptime { get; }
        public LabelPart Fps { get; }

        internal VisualElement Root { get; }

        internal StatusBar()
        {
            Root = PackageResources.InstantiateElement("Window/StatusBar", "status-bar");
            // 1 行の Log がホイールやドラッグで末尾から外れると、追従が止まり、最新の行が出なくなる。帯には、ほかにホイールで動かすものがない
            Root.RegisterCallback<WheelEvent>(evt => evt.StopPropagation(), TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerDownEvent>(StopLogDrag, TrickleDown.TrickleDown);
            // 組み込みの要素を先に足し、ユーザの要素をその右へ並べる
            Clock = Add(new LabelPart(string.Empty));
            Uptime = Add(new LabelPart(string.Empty));
            Fps = Add(new LabelPart(string.Empty));
            Clock.Root.AddToClassList("uitkimgui-status-bar__clock");
            Uptime.Root.AddToClassList("uitkimgui-status-bar__uptime");
            Fps.Root.AddToClassList("uitkimgui-status-bar__fps");

            // 最初の Tick までの間、帯が空に見えないようにする。FPS は 0.5 秒たつまで値がない
            Clock.Label.Value = StatusBarFormat.Clock(DateTime.Now);
            Uptime.Label.Value = StatusBarFormat.Uptime(0d);
            Fps.Label.Value = StatusBarFormat.FpsPlaceholder;
        }

        public TPart Add<TPart>(TPart part) where TPart : UIPart
        {
            if (isDisposed)
            {
                part.DisposeIfUnplaced();
                throw new ObjectDisposedException(nameof(StatusBar));
            }

            // 元の置き場所の一覧に残ったまま移すと、元の置き場所を破棄したとき、移したパーツも破棄される
            if (part.IsPlaced)
            {
                throw new InvalidOperationException("パーツは、すでに置かれている");
            }

            Root.Add(part.Root);
            parts.Add(part);
            return part;
        }

        public void Dispose()
        {
            isDisposed = true;
            foreach (var part in parts)
            {
                part.Dispose();
            }
            parts.Clear();
            Root.RemoveFromHierarchy();
        }

        private static void StopLogDrag(PointerDownEvent evt)
        {
            for (var element = evt.target as VisualElement; element != null; element = element.parent)
            {
                if (element.ClassListContains("uitkimgui-log"))
                {
                    evt.StopPropagation();
                    return;
                }
            }
        }

        // 文字列を作るのは、表示が変わるときだけ。毎フレームは、数を数えるだけにする
        internal void Tick(DateTime now, double uptimeSeconds, float unscaledDeltaSeconds)
        {
            // 秒の欄どうしの比較だと、60 秒の倍数のあいだ Tick がなかったとき、古い時刻が残る
            var clockSecond = now.Ticks / TimeSpan.TicksPerSecond;
            if (clockSecond != lastClockSecond)
            {
                lastClockSecond = clockSecond;
                Clock.Label.Value = StatusBarFormat.Clock(now);
            }

            var uptimeSecond = (long)uptimeSeconds;
            if (uptimeSecond != lastUptimeSecond)
            {
                lastUptimeSecond = uptimeSecond;
                Uptime.Label.Value = StatusBarFormat.Uptime(uptimeSeconds);
            }

            frameCount++;
            fpsElapsedSeconds += unscaledDeltaSeconds;
            if (fpsElapsedSeconds >= FpsWindowSeconds)
            {
                Fps.Label.Value = StatusBarFormat.Fps((int)Math.Round(frameCount / fpsElapsedSeconds));
                frameCount = 0;
                fpsElapsedSeconds = 0f;
            }
        }
    }
}
