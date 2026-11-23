using UnityEngine;

namespace UitkImgui
{
    internal static class CurveGrid
    {
        // 線の本数は、刻みを範囲の 4 分の 1 ほどにするので、数本になる。それを大きく超えるのは、範囲や刻みが壊れているとき
        private const double MaxLineCount = 100d;
        // int に収まり、i * step が精度を保てる範囲
        private const double MaxLineIndex = 1e9d;
        // 線の番号を整数に丸めるときの、浮動小数点の誤差の許容
        private const double IndexTolerance = 1e-4d;

        // begin から end までに引く線の番号 (線の位置は、番号 * step) の範囲。
        // 外から Infinity や NaN を含むカーブが入ると、範囲や刻みが壊れ、ループが何十億回も回るので、引かない
        internal static bool TryGetLineIndexRange(float begin, float end, float step, out int firstIndex, out int lastIndex)
        {
            firstIndex = 0;
            lastIndex = -1;
            if (!float.IsFinite(step) || step <= 0f)
            {
                return false;
            }

            var first = System.Math.Ceiling(begin / (double)step - IndexTolerance);
            var last = System.Math.Floor(end / (double)step + IndexTolerance);
            // NaN との比較は偽になるので、NaN は、使えない側に倒れる
            var isUsable = last - first <= MaxLineCount && System.Math.Abs(first) < MaxLineIndex && System.Math.Abs(last) < MaxLineIndex;
            if (!isUsable)
            {
                return false;
            }
            firstIndex = (int)first;
            lastIndex = (int)last;
            return true;
        }

        // 1、2、5 の 10 の冪倍のうち、span を targetLineCount 本ほどに区切る値
        internal static float NiceStep(float span, int targetLineCount)
        {
            var rawStep = span / targetLineCount;
            var magnitude = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(rawStep)));
            var normalized = rawStep / magnitude;
            if (normalized < 1.5f)
            {
                return magnitude;
            }
            if (normalized < 3.5f)
            {
                return 2f * magnitude;
            }
            if (normalized < 7.5f)
            {
                return 5f * magnitude;
            }
            return 10f * magnitude;
        }
    }
}
