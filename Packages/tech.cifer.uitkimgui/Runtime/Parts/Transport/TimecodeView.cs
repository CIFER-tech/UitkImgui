using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    // 毎フレーム時刻が書かれるので、変わった欄だけ文字を差し替え、00〜99 は作り置きの文字列を使って確保しない
    internal sealed class TimecodeView : VisualElement
    {
        private const int FieldCount = 4;

        private static readonly string[] TwoDigits = CreateTwoDigits();

        private readonly Label[] fieldLabels = new Label[FieldCount];
        private readonly int[] shownFields = { -1, -1, -1, -1 };

        internal TimecodeView()
        {
            AddToClassList("uitkimgui-transport__timecode");
            for (var i = 0; i < FieldCount; i++)
            {
                if (i > 0)
                {
                    Add(new Label(":"));
                }
                fieldLabels[i] = new Label();
                Add(fieldLabels[i]);
            }
        }

        internal static string Format(float seconds, float frameRate)
        {
            Split(seconds, frameRate, out var hours, out var minutes, out var secondsPart, out var frames);
            return string.Concat(
                TextOf(hours), ":", TextOf(minutes), ":", TextOf(secondsPart), ":", TextOf(frames));
        }

        internal void Show(float seconds, float frameRate)
        {
            Split(seconds, frameRate, out var hours, out var minutes, out var secondsPart, out var frames);
            ShowField(0, hours);
            ShowField(1, minutes);
            ShowField(2, secondsPart);
            ShowField(3, frames);
        }

        // ff は、1 秒の中でのフレーム番号。フレームレートが小数でも、コマ送りと同じ 1 / frameRate 秒の格子でフレームを数え、
        // 桁は近い整数のフレーム数で区切る (ドロップフレームは扱わない)
        private static void Split(float seconds, float frameRate, out int hours, out int minutes, out int secondsPart, out int frames)
        {
            var framesPerSecond = Mathf.Max(1, Mathf.RoundToInt(frameRate));
            var totalFrames = Mathf.Max(0, Mathf.RoundToInt(seconds * Mathf.Max(frameRate, 1f)));
            var totalSeconds = totalFrames / framesPerSecond;
            frames = totalFrames % framesPerSecond;
            secondsPart = totalSeconds % 60;
            minutes = totalSeconds / 60 % 60;
            hours = totalSeconds / 3600;
        }

        private void ShowField(int index, int value)
        {
            if (shownFields[index] == value)
            {
                return;
            }
            shownFields[index] = value;
            fieldLabels[index].text = TextOf(value);
        }

        private static string TextOf(int value)
        {
            return value < TwoDigits.Length ? TwoDigits[value] : value.ToString();
        }

        private static string[] CreateTwoDigits()
        {
            var texts = new string[100];
            for (var i = 0; i < texts.Length; i++)
            {
                texts[i] = i.ToString("00");
            }
            return texts;
        }
    }
}
