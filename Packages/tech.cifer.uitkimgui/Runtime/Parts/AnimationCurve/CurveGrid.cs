using UnityEngine;

namespace UitkImgui
{
    internal static class CurveGrid
    {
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
