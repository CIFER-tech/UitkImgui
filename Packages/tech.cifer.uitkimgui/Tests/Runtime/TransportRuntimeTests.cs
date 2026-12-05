using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class TransportRuntimeTests
    {
        private const int LeftButton = 0;
        private const int RightButton = 1;

        [TearDown]
        public void TearDown()
        {
            var document = Object.FindAnyObjectByType<UIDocument>();
            if (document != null)
            {
                Object.Destroy(document.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator SeekSliderMovesValueAndRaisesSeeked()
        {
            var transport = CreateTransport(out var seeks);
            yield return null;

            transport.Root.Q<Slider>("seek").value = 4f;

            Assert.AreEqual(4f, transport.Value.Value);
            CollectionAssert.AreEqual(new[] { 4f }, seeks);
        }

        [UnityTest]
        public IEnumerator StepButtonsMoveOneFrameAndPause()
        {
            var transport = CreateTransport(out var seeks, initialTime: 1f);
            yield return null;
            transport.IsPlaying.Value = true;

            Click(transport.Root.Q<Button>("stepForward"));

            Assert.AreEqual(1f + 1f / 30f, transport.Value.Value, 1e-5f, "1 フレーム進まない");
            Assert.IsFalse(transport.IsPlaying.Value, "コマ送りで一時停止にならない");

            Click(transport.Root.Q<Button>("stepBack"));

            Assert.AreEqual(1f, transport.Value.Value, 1e-5f, "1 フレーム戻らない");
            Assert.AreEqual(2, seeks.Count);
        }

        [UnityTest]
        public IEnumerator ToStartResetsValueAndKeepsPlaying()
        {
            var transport = CreateTransport(out var seeks, initialTime: 5f);
            yield return null;
            transport.IsPlaying.Value = true;

            Click(transport.Root.Q<Button>("toStart"));

            Assert.AreEqual(0f, transport.Value.Value);
            Assert.IsTrue(transport.IsPlaying.Value);
            CollectionAssert.AreEqual(new[] { 0f }, seeks);
        }

        [UnityTest]
        public IEnumerator PlayAndLoopButtonsToggle()
        {
            var transport = CreateTransport(out _);
            yield return null;

            Click(transport.Root.Q<Button>("play"));
            Click(transport.Root.Q<Button>("loop"));

            Assert.IsTrue(transport.IsPlaying.Value, "再生にならない");
            Assert.IsTrue(transport.IsLooping.Value, "ループにならない");

            Click(transport.Root.Q<Button>("play"));

            Assert.IsFalse(transport.IsPlaying.Value, "一時停止にならない");
        }

        [UnityTest]
        public IEnumerator RecordButtonRaisesRecordClickedWithoutChangingRecording()
        {
            var transport = CreateTransport(out _);
            transport.IsRecordButtonVisible.Value = true;
            var clickCount = 0;
            transport.RecordClicked += () => clickCount++;
            yield return null;

            Click(transport.Root.Q<Button>("record"));

            Assert.AreEqual(1, clickCount, "押下が通知されない");
            Assert.IsFalse(transport.IsRecording.Value, "部品が録画の状態を変えた");
        }

        [UnityTest]
        public IEnumerator ControlsWithRecordButtonFitInDefaultWidthWindow()
        {
            var window = UI.AddGenre("TransportWidth").AddWindow("Window");
            var transport = window.AddTransport(10f, 30f);
            transport.IsRecordButtonVisible.Value = true;
            // 保存した窓の大きさが残っていても、既定の幅で確かめる
            window.SetBounds(new Rect(100f, 100f, 280f, 200f));
            yield return null;
            yield return null;

            var loop = transport.Root.Q<Button>("loop");

            Assert.LessOrEqual(loop.worldBound.xMax, transport.Root.worldBound.xMax, "右端のループボタンが横にはみ出す");
            Assert.LessOrEqual(loop.worldBound.yMax, transport.Root.worldBound.yMax, "次の行へ送った分だけ、部品が高くならない");
        }

        [UnityTest]
        public IEnumerator TimecodesWrapTogetherInNarrowWindow()
        {
            var window = UI.AddGenre("TransportWidth").AddWindow("Window");
            var transport = window.AddTransport(10f, 30f);
            transport.IsRecordButtonVisible.Value = true;
            window.SetBounds(new Rect(100f, 100f, 240f, 200f));
            yield return null;
            yield return null;

            var current = transport.Root.Q("current").worldBound;
            var duration = transport.Root.Q("duration").worldBound;
            Assert.Greater(current.y, transport.Root.Q<Button>("play").worldBound.y, "タイムコードが次の行へ送られず、確かめる状況になっていない");
            Assert.Greater(duration.width, 0f, "長さのタイムコードがレイアウトされていない");
            Assert.AreEqual(current.y, duration.y, "現在時刻と長さが別の行に分かれる");
        }

        [UnityTest]
        public IEnumerator SeekedIsNotRaisedWhenNothingMovesOrHostShrinksDuration()
        {
            var duration = new UiValue<float>(10f);
            var window = UI.AddGenre("Transport").AddWindow("Window");
            var transport = window.AddTransport(duration, 30f, 8f);
            var seeks = new List<float>();
            transport.Seeked += seeks.Add;
            yield return null;

            duration.Value = 5f;
            Assert.AreEqual(5f, transport.Value.Value, "長さが縮んでも時刻が収まらない");

            transport.Value.Value = 0f;
            Click(transport.Root.Q<Button>("stepBack"));

            CollectionAssert.IsEmpty(seeks, "利用側の変更や、動かないコマ送りで Seeked が出た");
        }

        [UnityTest]
        public IEnumerator ThumbStaysWhileDraggingAndFollowsAfterRelease()
        {
            var transport = CreateTransport(out _);
            yield return null;
            yield return null;
            var seekSlider = transport.Root.Q<Slider>("seek");
            var track = seekSlider.Q(className: Slider.dragContainerUssClassName);

            SendPointer(track, EventType.MouseDown, track.worldBound.center, LeftButton);
            var draggedTime = seekSlider.value;
            transport.Value.Value = 9f;

            Assert.AreEqual(draggedTime, seekSlider.value, "操作中のつまみが動いた");

            SendPointer(track, EventType.MouseUp, track.worldBound.center, LeftButton);

            Assert.AreEqual(9f, seekSlider.value, "離したあと、つまみが時刻に合わない");

            transport.Value.Value = 2f;

            Assert.AreEqual(2f, seekSlider.value, "離したあと、つまみが時刻に追従しない");
        }

        [UnityTest]
        public IEnumerator ThumbStaysWhileHeldWithoutMoving()
        {
            var transport = CreateTransport(out var seeks, initialTime: 5f);
            yield return null;
            yield return null;
            var seekSlider = transport.Root.Q<Slider>("seek");
            var thumb = seekSlider.Q(className: Slider.draggerUssClassName);

            SendPointer(thumb, EventType.MouseDown, thumb.worldBound.center, LeftButton);
            CollectionAssert.IsEmpty(seeks, "つまみを押しただけで時刻が変わった");
            transport.Value.Value = 9f;

            Assert.AreEqual(5f, seekSlider.value, "押さえているつまみが動いた");

            SendPointer(thumb, EventType.MouseUp, thumb.worldBound.center, LeftButton);
        }

        // スライダは左ボタン以外ではポインタをキャプチャしないので、外で離すと PointerUp がスライダに届かない
        [UnityTest]
        public IEnumerator ThumbFollowsValueAfterRightClickReleasedOutside()
        {
            var transport = CreateTransport(out _);
            yield return null;
            yield return null;
            var seekSlider = transport.Root.Q<Slider>("seek");
            var track = seekSlider.Q(className: Slider.dragContainerUssClassName);
            var outside = transport.Root.Q("current");

            SendPointer(track, EventType.MouseDown, track.worldBound.center, RightButton);
            SendPointer(outside, EventType.MouseUp, outside.worldBound.center, RightButton);
            transport.Value.Value = 3f;

            Assert.AreEqual(3f, seekSlider.value, "つまみが時刻に追従しない");
        }

        [UnityTest]
        public IEnumerator ShrinkingDurationWhileDraggingDoesNotRaiseSeeked()
        {
            var transport = CreateTransport(out var seeks);
            yield return null;
            yield return null;
            var seekSlider = transport.Root.Q<Slider>("seek");
            var track = seekSlider.Q(className: Slider.dragContainerUssClassName);
            SendPointer(track, EventType.MouseDown, track.worldBound.center, LeftButton);
            var draggedTime = seekSlider.value;
            seeks.Clear();

            transport.Value.Value = 2f;
            Assert.AreEqual(draggedTime, seekSlider.value, "操作中になっていない");
            transport.Duration.Value = 3f;

            CollectionAssert.IsEmpty(seeks, "つまみを動かしていないのに Seeked が出た");

            SendPointer(track, EventType.MouseUp, track.worldBound.center, LeftButton);
        }

        [UnityTest]
        public IEnumerator ThumbStaysAtPressedTimeWhenHostWritesInSeeked()
        {
            var transport = CreateTransport(out var seeks);
            transport.Seeked += _ => transport.Value.Value = 9f;
            yield return null;
            yield return null;
            var seekSlider = transport.Root.Q<Slider>("seek");
            var track = seekSlider.Q(className: Slider.dragContainerUssClassName);

            SendPointer(track, EventType.MouseDown, track.worldBound.center, LeftButton);

            Assert.AreEqual(seeks[0], seekSlider.value, "押している最中のつまみが動いた");

            SendPointer(track, EventType.MouseUp, track.worldBound.center, LeftButton);

            Assert.AreEqual(9f, seekSlider.value, "離したあと、つまみが時刻に合わない");
        }

        [UnityTest]
        public IEnumerator SpeedDropdownKeepsWidthAndShowsLongestNameWhenWindowIsWidened()
        {
            var window = UI.AddGenre("TransportSpeed").AddWindow("Window");
            var transport = window.AddTransport(10f, 30f);
            // 保存した窓の大きさが残っていても、狭い状態から始める
            window.SetBounds(new Rect(100f, 100f, 360f, 200f));
            transport.Speed.Value = 0.25f;
            yield return null;
            yield return null;
            var speed = transport.Root.Q<DropdownField>("speed");
            var narrowWidth = speed.layout.width;

            window.SetBounds(new Rect(100f, 100f, 600f, 200f));
            yield return null;
            yield return null;

            Assert.AreEqual(600f, window.Root.layout.width, "窓が広がっていない");
            Assert.AreEqual(narrowWidth, speed.layout.width, "窓を広げると、速度の欄の幅が変わる");
            var text = speed.Q<TextElement>(className: DropdownField.textUssClassName);
            var textWidth = text.MeasureTextSize(text.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
            Assert.LessOrEqual(textWidth, text.contentRect.width, "一番長い速度の名前が切れる");
        }

        [UnityTest]
        public IEnumerator SpeedDropdownWidensOnlyForNamesLongerThanChoices()
        {
            var window = UI.AddGenre("TransportSpeed").AddWindow("Window");
            var transport = window.AddTransport(10f, 30f);
            window.SetBounds(new Rect(100f, 100f, 600f, 200f));
            yield return null;
            var speed = transport.Root.Q<DropdownField>("speed");
            transport.Speed.Value = 1f;
            yield return null;
            yield return null;
            var shortNameWidth = speed.layout.width;

            transport.Speed.Value = 0.25f;
            yield return null;
            yield return null;
            Assert.AreEqual(shortNameWidth, speed.layout.width, "選択肢を切り替えると、速度の欄の幅が変わる");

            transport.Speed.Value = 1f / 3f;
            yield return null;
            yield return null;
            Assert.Greater(speed.layout.width, shortNameWidth, "桁の多い速度で、欄が広がらない");
            var text = speed.Q<TextElement>(className: DropdownField.textUssClassName);
            var textWidth = text.MeasureTextSize(text.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
            Assert.LessOrEqual(textWidth, text.contentRect.width, "桁の多い速度が切れる");
        }

        private static TransportPart CreateTransport(out List<float> seeks, float initialTime = 0f)
        {
            var window = UI.AddGenre("Transport").AddWindow("Window");
            var transport = window.AddTransport(10f, 30f, initialTime);
            var seekList = new List<float>();
            transport.Seeked += seekList.Add;
            seeks = seekList;
            return transport;
        }

        private static void SendPointer(VisualElement target, EventType type, Vector2 position, int button)
        {
            var systemEvent = new Event { type = type, mousePosition = position, button = button };
            using EventBase pointerEvent = type == EventType.MouseDown
                ? PointerDownEvent.GetPooled(systemEvent)
                : PointerUpEvent.GetPooled(systemEvent);
            target.SendEvent(pointerEvent);
        }

        private static void Click(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }
    }
}
