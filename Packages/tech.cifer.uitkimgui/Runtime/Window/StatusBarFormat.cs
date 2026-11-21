using System;
using System.Globalization;

namespace UitkImgui
{
    internal static class StatusBarFormat
    {
        internal const string FpsPlaceholder = "-- FPS";

        internal static string Clock(DateTime time)
        {
            return time.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        }

        // 24 時間を超えても、日に繰り上げず、時間の桁を増やす
        internal static string Uptime(double seconds)
        {
            var totalSeconds = (long)Math.Max(seconds, 0d);
            var hours = totalSeconds / 3600;
            var minutes = totalSeconds % 3600 / 60;
            return "Up " + hours.ToString("00", CultureInfo.InvariantCulture) + ":" + minutes.ToString("00", CultureInfo.InvariantCulture)
                + ":" + (totalSeconds % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        internal static string Fps(int framesPerSecond)
        {
            return framesPerSecond.ToString(CultureInfo.InvariantCulture) + " FPS";
        }
    }
}
