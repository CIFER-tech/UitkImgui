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
        // x が左右、y が上下の余白
        private readonly Vector2 padding;
        private readonly float beginTime;
        private readonly float timeSpan;
        private readonly float minValue;
        private readonly float valueSpan;

        internal float PixelsPerTime
        {
            get { return (area.width - padding.x * 2f) / timeSpan; }
        }

        internal float PixelsPerValue
        {
            get { return (area.height - padding.y * 2f) / valueSpan; }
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

        private bool HasPlotArea
        {
            get { return area.width > padding.x * 2f && area.height > padding.y * 2f; }
        }

        internal Rect PlotArea
        {
            get
            {
                return new Rect(
                    area.x + padding.x, area.y + padding.y, area.width - padding.x * 2f, area.height - padding.y * 2f);
            }
        }

        // 範囲を、終端との引き算で作り直すと、開始が大きく幅が小さいとき、float の精度が落ちて積み重なるので、幅で受け取る
        private CurveViewport(Rect area, Vector2 padding, float beginTime, float timeSpan, float minValue, float valueSpan)
        {
            this.area = area;
            this.padding = padding;
            this.beginTime = beginTime;
            this.minValue = minValue;
            this.timeSpan = Mathf.Max(timeSpan, MinSpan);
            this.valueSpan = Mathf.Max(valueSpan, MinSpan);
        }

        private CurveViewport(CurveViewport source, Rect newArea)
        {
            area = newArea;
            padding = source.padding;
            beginTime = source.beginTime;
            timeSpan = source.timeSpan;
            minValue = source.minValue;
            valueSpan = source.valueSpan;
        }

        internal static CurveViewport Fit(AnimationCurve curve, Rect area, float padding)
        {
            return Fit(curve, area, new Vector2(padding, padding));
        }

        // curve は 2 つ以上のキーを持つこと
        internal static CurveViewport Fit(AnimationCurve curve, Rect area, Vector2 padding)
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
            return new CurveViewport(area, padding, beginTime, endTime - beginTime, minValue, maxValue - minValue);
        }

        internal Vector2 ToPosition(float time, float value)
        {
            var timeRatio = (time - beginTime) / timeSpan;
            var valueRatio = (value - minValue) / valueSpan;
            // 範囲の外 (表示範囲に入らない value = 0 の線など) は、端に張り付かず、範囲の外の位置を返す
            return new Vector2(
                area.x + Mathf.LerpUnclamped(padding.x, area.width - padding.x, timeRatio),
                area.y + Mathf.LerpUnclamped(area.height - padding.y, padding.y, valueRatio));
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
            var ratio = ToRatio(position);
            return new Vector2(
                beginTime + Mathf.Clamp01(ratio.x) * timeSpan, minValue + Mathf.Clamp01(ratio.y) * valueSpan);
        }

        // 範囲は変えず、領域だけを差し替える。ウィンドウの大きさが変わったとき用。
        // 描画や当たり判定のたびに呼ばれるので、幅を、終端との引き算で作り直さず、そのまま引き継ぐ
        internal CurveViewport WithArea(Rect newArea)
        {
            return new CurveViewport(this, newArea);
        }

        // anchorPosition の下にある time と value を動かさずに、factor 倍に拡大する (1 より小さいと縮小)。
        // 領域が余白より小さいと、割り算が 0 や負になり、範囲に NaN が入って戻らなくなるので、何もしない
        internal CurveViewport Zoomed(Vector2 anchorPosition, float factor)
        {
            if (!HasPlotArea)
            {
                return this;
            }

            var ratio = ToRatio(anchorPosition);
            var anchorTime = beginTime + ratio.x * timeSpan;
            var anchorValue = minValue + ratio.y * valueSpan;

            // Fit は、下限より狭い幅も作るので、今の幅を基準に収め、拡大の一歩で、幅が逆に広がらないようにする
            var newTimeSpan = Mathf.Clamp(timeSpan / factor, Mathf.Min(MinZoomSpan, timeSpan), Mathf.Max(MaxZoomSpan, timeSpan));
            var newValueSpan = Mathf.Clamp(valueSpan / factor, Mathf.Min(MinZoomSpan, valueSpan), Mathf.Max(MaxZoomSpan, valueSpan));
            var newBeginTime = anchorTime - ratio.x * newTimeSpan;
            var newMinValue = anchorValue - ratio.y * newValueSpan;
            return new CurveViewport(area, padding, newBeginTime, newTimeSpan, newMinValue, newValueSpan);
        }

        // pixelDelta だけ、見ている中身が同じ向きに動いて見えるよう、範囲を逆へずらす
        internal CurveViewport Panned(Vector2 pixelDelta)
        {
            if (!HasPlotArea)
            {
                return this;
            }

            var timeShift = -pixelDelta.x / PixelsPerTime;
            var valueShift = pixelDelta.y / PixelsPerValue;
            return new CurveViewport(area, padding, beginTime + timeShift, timeSpan, minValue + valueShift, valueSpan);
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

        // 範囲の端を 0 と 1 とする、範囲の中の割合。範囲の外は、0 より小さい値と、1 より大きい値になる
        private Vector2 ToRatio(Vector2 position)
        {
            return new Vector2(
                (position.x - area.x - padding.x) / (area.width - padding.x * 2f),
                (area.y + area.height - padding.y - position.y) / (area.height - padding.y * 2f));
        }
    }
}
