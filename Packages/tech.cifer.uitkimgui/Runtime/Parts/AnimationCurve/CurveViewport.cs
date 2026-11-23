using UnityEngine;

namespace UitkImgui
{
    // time と value の範囲を、描画領域の座標へ対応させる。value の上が画面の上
    internal readonly struct CurveViewport
    {
        private const int SampleCount = 64;
        private const float MinSpan = 1e-4f;
        // 値が一定で 0 のカーブは、範囲が 0 になり、編集できないので、0 を中央に置く幅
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
            // value = 0 を基準の線として見せるので、カーブが 0 から離れていても、範囲に入れる
            var minValue = 0f;
            var maxValue = 0f;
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

        // 範囲の外を指しても、範囲の端に収める。x が time、y が value
        internal Vector2 ToTimeValue(Vector2 position)
        {
            var timeRatio = Mathf.Clamp01((position.x - area.x - padding) / (area.width - padding * 2f));
            var valueRatio = Mathf.Clamp01((area.y + area.height - padding - position.y) / (area.height - padding * 2f));
            return new Vector2(beginTime + timeRatio * timeSpan, minValue + valueRatio * valueSpan);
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
