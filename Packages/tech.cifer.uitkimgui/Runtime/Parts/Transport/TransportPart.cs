using System;
using System.Collections.Generic;
using System.Globalization;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    // 時刻を進めるのは利用側。Value を毎フレーム書き込む。UI の操作で時刻が変わったときだけ OnSeek が出るので、
    // 利用側は OnSeek を受けて再生位置を動かし、自分の書き込みと区別できる
    public sealed class TransportPart : ValuePart<float, string>
    {
        private static readonly float[] SpeedChoices = { 0.25f, 0.5f, 1f, 2f, 4f };
        private static readonly string[] SpeedNames = { "0.25x", "0.5x", "1x", "2x", "4x" };

        private readonly Subject<float> seekSubject = new();
        private readonly Slider seekSlider;
        private readonly TimecodeView currentTimecode = new();
        private readonly TimecodeView durationTimecode = new();
        private bool isScrubbing;
        private int pressedPointerId;

        public ReactiveProperty<float> Duration { get; }
        public ReactiveProperty<float> FrameRate { get; }
        public ReactiveProperty<bool> IsPlaying { get; } = new(false);
        public ReactiveProperty<bool> IsLooping { get; } = new(false);
        public ReactiveProperty<float> Speed { get; } = new(1f);
        public Observable<float> OnSeek => seekSubject;

        internal TransportPart(Bindable<float> duration, Bindable<float> frameRate, float initialTime)
            : base("Transport", string.Empty, initialTime)
        {
            Disposables.Add(seekSubject);
            Disposables.Add(IsPlaying);
            Disposables.Add(IsLooping);
            Disposables.Add(Speed);
            Duration = BindProperty(duration);
            FrameRate = BindProperty(frameRate);
            seekSlider = Root.Q<Slider>("seek");
            Root.Q("current").Add(currentTimecode);
            Root.Q("duration").Add(durationTimecode);

            BindSeekSlider();
            BindButtons();
            BindSpeed(Root.Q<DropdownField>("speed"));
            BindCurrent(
                () => TimecodeView.Format(Value.Value, FrameRate.Value) + " / " + TimecodeView.Format(Duration.Value, FrameRate.Value),
                Value.AsUnitObservable(),
                Duration.AsUnitObservable(),
                FrameRate.AsUnitObservable());
        }

        private void BindSeekSlider()
        {
            seekSlider.lowValue = 0f;
            Duration.Subscribe(duration =>
                {
                    var highest = Mathf.Max(0f, duration);
                    // 長さが縮んだとき、時刻が長さの外に残らないようにする。
                    // つまみは範囲の外の値を丸めるので、伸びるときは範囲を先に広げ、縮むときは値を先に収める。
                    // 縮める前に値を収めないと、つまみが自分で値を丸めて変更イベントを出し (= OnSeek になり)、広げる前に値を入れると、元の位置へ戻らない
                    if (highest > seekSlider.highValue)
                    {
                        seekSlider.highValue = highest;
                    }
                    Value.Value = Mathf.Clamp(Value.Value, 0f, highest);
                    // 操作中のつまみは動かさない。終わったときに EndScrubbing が合わせる
                    if (!isScrubbing)
                    {
                        seekSlider.SetValueWithoutNotify(Value.Value);
                    }
                    if (highest < seekSlider.highValue)
                    {
                        // 操作中でも、範囲の外になるつまみは先に収める
                        seekSlider.SetValueWithoutNotify(Mathf.Min(seekSlider.value, highest));
                        seekSlider.highValue = highest;
                    }
                    durationTimecode.Show(highest, FrameRate.Value);
                })
                .AddTo(Disposables);
            FrameRate.Subscribe(frameRate =>
                {
                    currentTimecode.Show(Value.Value, frameRate);
                    durationTimecode.Show(Duration.Value, frameRate);
                })
                .AddTo(Disposables);
            Value.Subscribe(time =>
                {
                    var clamped = Mathf.Clamp(time, 0f, Mathf.Max(0f, Duration.Value));
                    if (clamped != time)
                    {
                        Value.Value = clamped;
                        return;
                    }
                    // つまみを動かしている間は、利用側が書いた時刻でつまみを戻さない
                    if (!isScrubbing)
                    {
                        seekSlider.SetValueWithoutNotify(time);
                    }
                    currentTimecode.Show(time, FrameRate.Value);
                })
                .AddTo(Disposables);

            var dragContainer = seekSlider.Q(className: Slider.dragContainerUssClassName);
            // 範囲を変えたときの丸めでも変更イベントが出るので、時刻が変わらないものは操作として扱わない
            seekSlider.RegisterValueChangedCallback(changeEvent =>
            {
                if (changeEvent.newValue != Value.Value)
                {
                    // 押した瞬間のシークは PointerCaptureEvent より先に来る。
                    // 利用側が OnSeek で書く時刻へつまみが動かないよう、ここでもキャプチャを調べる
                    isScrubbing = isScrubbing || dragContainer.HasPointerCapture(pressedPointerId);
                    SeekTo(changeEvent.newValue);
                }
            });
            seekSlider.RegisterCallback<PointerDownEvent>(evt => pressedPointerId = evt.pointerId, TrickleDown.TrickleDown);
            // キャプチャ中のポインタの PointerUp と PointerCancel は、キャプチャした子要素にしか届かない。
            // また、スライダは左ボタン以外をキャプチャしないので、押下を操作の始まりにすると、外で離したときに操作中のまま残る。
            // そのため、操作の始まりと終わりは、キャプチャの開始と解除で判断する
            seekSlider.RegisterCallback<PointerCaptureEvent>(_ => isScrubbing = true, TrickleDown.TrickleDown);
            seekSlider.RegisterCallback<PointerCaptureOutEvent>(_ => EndScrubbing(), TrickleDown.TrickleDown);
            seekSlider.RegisterCallback<DetachFromPanelEvent>(_ => EndScrubbing());
        }

        // 操作中に利用側が書いた時刻は、つまみへ写していないので、終わったときに合わせる
        private void EndScrubbing()
        {
            isScrubbing = false;
            seekSlider.SetValueWithoutNotify(Value.Value);
        }

        private void BindButtons()
        {
            var playIcon = AddIcon("play", TransportIconKind.Play, () => IsPlaying.Value = !IsPlaying.Value);
            IsPlaying.Subscribe(isPlaying => playIcon.Kind = isPlaying ? TransportIconKind.Pause : TransportIconKind.Play)
                .AddTo(Disposables);

            AddIcon("toStart", TransportIconKind.ToStart, () => SeekTo(0f));
            AddIcon("stepBack", TransportIconKind.StepBack, () => StepFrames(-1));
            AddIcon("stepForward", TransportIconKind.StepForward, () => StepFrames(1));

            var loopButton = Root.Q<Button>("loop");
            AddIcon("loop", TransportIconKind.Loop, () => IsLooping.Value = !IsLooping.Value);
            IsLooping.Subscribe(isLooping => loopButton.EnableInClassList("uitkimgui-part__row-button--selected", isLooping))
                .AddTo(Disposables);
        }

        private TransportIcon AddIcon(string buttonName, TransportIconKind kind, Action onClick)
        {
            var button = Root.Q<Button>(buttonName);
            var icon = new TransportIcon(kind);
            button.Add(icon);
            button.clicked += onClick;
            return icon;
        }

        private void BindSpeed(DropdownField dropdown)
        {
            dropdown.choices = new List<string>(SpeedNames);
            Speed.Subscribe(speed => dropdown.SetValueWithoutNotify(SpeedNameOf(speed))).AddTo(Disposables);
            dropdown.RegisterValueChangedCallback(_ =>
            {
                if (dropdown.index >= 0)
                {
                    Speed.Value = SpeedChoices[dropdown.index];
                }
            });
        }

        private static string SpeedNameOf(float speed)
        {
            var index = Array.IndexOf(SpeedChoices, speed);
            return index >= 0 ? SpeedNames[index] : speed.ToString(CultureInfo.InvariantCulture) + "x";
        }

        private void StepFrames(int frameCount)
        {
            IsPlaying.Value = false;
            // シークバで格子の間に置かれた時刻から押しても、フレームの格子の上へ載るよう、フレーム番号へ丸めてから進める
            var framesPerSecond = Mathf.Max(FrameRate.Value, 1f);
            SeekTo((Mathf.Round(Value.Value * framesPerSecond) + frameCount) / framesPerSecond);
        }

        private void SeekTo(float time)
        {
            var before = Value.Value;
            Value.Value = time;
            if (Value.Value != before)
            {
                seekSubject.OnNext(Value.Value);
            }
        }
    }
}
