using UnityEngine;

namespace UitkImgui
{
    // time と value の範囲を、描画領域の座標へ対応させる。value の上が画面の上
    internal readonly struct CurveViewport
    {
        private const int SampleCount = 64;
        private const float MinSpan = 1e-4f;
        private const float PositionTolerance = 0.01f;
        // 拡大しすぎて浮動小数点の精度が尽きたり、縮小しすぎて線が潰れたりしない範囲
        private const float MinZoomSpan = 1e-3f;
        private const float MaxZoomSpan = 1e6f;
        // 値が一定のカーブは、範囲が 0 になり、編集できないので、値を中央に置く幅
        private const float FlatCurveHalfSpan = 0.5f;

        private readonly Rect area;
        private readonly float padding;
        private readonly float beginTime;
        private readonly float timeSpan;
        private readonly float minValue;
        private readonly float valueSpan;

        internal float PixelsPerTime
        {
            get { return (area.width - padding * 2f) / timeSpan; }
        }

        internal float PixelsPerValue
        {
            get { return (area.height - padding * 2f) / valueSpan; }
        }

        internal float BeginTime
        {
            get { return beginTime; }
        }

        internal float EndTime
        {
            get { return beginTime + timeSpan; }
        }

        internal float MinValue
        {
            get { return minValue; }
        }

        internal float MaxValue
        {
            get { return minValue + valueSpan; }
        }

        internal Rect Area
        {
            get { return area; }
        }

        // カーブを描く領域。area から余白を除いたもの
        internal Rect PlotArea
        {
            get { return new Rect(area.x + padding, area.y + padding, area.width - padding * 2f, area.height - padding * 2f); }
        }

        private CurveViewport(Rect area, float padding, float beginTime, float endTime, float minValue, float maxValue)
        {
            this.area = area;
            this.padding = padding;
            this.beginTime = beginTime;
            this.minValue = minValue;
            timeSpan = Mathf.Max(endTime - beginTime, MinSpan);
            valueSpan = Mathf.Max(maxValue - minValue, MinSpan);
        }

        // curve は 2 つ以上のキーを持つこと
        internal static CurveViewport Fit(AnimationCurve curve, Rect area, float padding)
        {
            var beginTime = curve[0].time;
            var endTime = curve[curve.length - 1].time;
            var minValue = float.MaxValue;
            var maxValue = float.MinValue;
            // キーの間でふくらむ値も範囲に入れる
            for (var i = 0; i <= SampleCount; i++)
            {
                var value = curve.Evaluate(Mathf.Lerp(beginTime, endTime, i / (float)SampleCount));
                minValue = Mathf.Min(minValue, value);
                maxValue = Mathf.Max(maxValue, value);
            }
            for (var i = 0; i < curve.length; i++)
            {
                minValue = Mathf.Min(minValue, curve[i].value);
                maxValue = Mathf.Max(maxValue, curve[i].value);
            }
            if (maxValue - minValue < MinSpan)
            {
                minValue -= FlatCurveHalfSpan;
                maxValue += FlatCurveHalfSpan;
            }
            return new CurveViewport(area, padding, beginTime, endTime, minValue, maxValue);
        }

        internal Vector2 ToPosition(float time, float value)
        {
            var timeRatio = (time - beginTime) / timeSpan;
            var valueRatio = (value - minValue) / valueSpan;
            // 範囲の外 (表示範囲に入らない value = 0 の線など) は、端に張り付かず、範囲の外の位置を返す
            return new Vector2(
                area.x + Mathf.LerpUnclamped(padding, area.width - padding, timeRatio),
                area.y + Mathf.LerpUnclamped(area.height - padding, padding, valueRatio));
        }

        // 範囲の端の線は、浮動小数点の誤差で外れて消えないよう、わずかに広げて見る
        internal bool IsInPlotX(float x)
        {
            var plot = PlotArea;
            return x >= plot.xMin - PositionTolerance && x <= plot.xMax + PositionTolerance;
        }

        internal bool IsInPlotY(float y)
        {
            var plot = PlotArea;
            return y >= plot.yMin - PositionTolerance && y <= plot.yMax + PositionTolerance;
        }

        // 範囲の外を指しても、範囲の端に収める。x が time、y が value
        internal Vector2 ToTimeValue(Vector2 position)
        {
            var timeRatio = Mathf.Clamp01((position.x - area.x - padding) / (area.width - padding * 2f));
            var valueRatio = Mathf.Clamp01((area.y + area.height - padding - position.y) / (area.height - padding * 2f));
            return new Vector2(beginTime + timeRatio * timeSpan, minValue + valueRatio * valueSpan);
        }

        // 範囲の外の x も、範囲を延長した time を返す
        internal float TimeAt(float x)
        {
            return beginTime + (x - area.x - padding) / (area.width - padding * 2f) * timeSpan;
        }

        // 範囲は変えず、領域だけを差し替える。ウィンドウの大きさが変わったとき用
        internal CurveViewport WithArea(Rect newArea)
        {
            return new CurveViewport(newArea, padding, beginTime, EndTime, minValue, MaxValue);
        }

        // anchorPosition の下にある time と value を動かさずに、factor 倍に拡大する (1 より小さいと縮小)
        internal CurveViewport Zoomed(Vector2 anchorPosition, float factor)
        {
            var timeRatio = (anchorPosition.x - area.x - padding) / (area.width - padding * 2f);
            var valueRatio = (area.y + area.height - padding - anchorPosition.y) / (area.height - padding * 2f);
            var anchorTime = beginTime + timeRatio * timeSpan;
            var anchorValue = minValue + valueRatio * valueSpan;

            var newTimeSpan = Mathf.Clamp(timeSpan / factor, MinZoomSpan, MaxZoomSpan);
            var newValueSpan = Mathf.Clamp(valueSpan / factor, MinZoomSpan, MaxZoomSpan);
            var newBeginTime = anchorTime - timeRatio * newTimeSpan;
            var newMinValue = anchorValue - valueRatio * newValueSpan;
            return new CurveViewport(
                area, padding, newBeginTime, newBeginTime + newTimeSpan, newMinValue, newMinValue + newValueSpan);
        }

        // pixelDelta だけ、見ている中身が同じ向きに動いて見えるよう、範囲を逆へずらす
        internal CurveViewport Panned(Vector2 pixelDelta)
        {
            var timeShift = -pixelDelta.x / PixelsPerTime;
            var valueShift = pixelDelta.y / PixelsPerValue;
            return new CurveViewport(
                area, padding, beginTime + timeShift, EndTime + timeShift, minValue + valueShift, MaxValue + valueShift);
        }

        // 傾きが急でも画面上の長さがそろうよう、向きだけを傾きから決める
        internal Vector2 ToHandleOffset(float slope, float length)
        {
            if (float.IsInfinity(slope))
            {
                return new Vector2(0f, slope > 0f ? -length : length);
            }
            return new Vector2(PixelsPerTime, -slope * PixelsPerValue).normalized * length;
        }

        // offset.x が 0 のときは、傾きが決まらないので、呼ぶ側で 0 を避ける
        internal float ToSlope(Vector2 offset)
        {
            return -offset.y / PixelsPerValue / (offset.x / PixelsPerTime);
        }
    }
}
