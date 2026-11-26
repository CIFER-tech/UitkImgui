using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class TransportRuntimeTests
    {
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
        public IEnumerator SeekSliderMovesValueAndRaisesOnSeek()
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
        public IEnumerator OnSeekIsNotRaisedWhenNothingMovesOrHostShrinksDuration()
        {
            var duration = new ReactiveProperty<float>(10f);
            var window = UI.AddWindow("Transport", "Window");
            var transport = window.AddTransport(duration, 30f, 8f);
            var seeks = new List<float>();
            transport.OnSeek.Subscribe(seeks.Add);
            yield return null;

            duration.Value = 5f;
            Assert.AreEqual(5f, transport.Value.Value, "長さが縮んでも時刻が収まらない");

            transport.Value.Value = 0f;
            Click(transport.Root.Q<Button>("stepBack"));

            CollectionAssert.IsEmpty(seeks, "利用側の変更や、動かないコマ送りで OnSeek が出た");
        }

        private static TransportPart CreateTransport(out List<float> seeks, float initialTime = 0f)
        {
            var window = UI.AddWindow("Transport", "Window");
            var transport = window.AddTransport(10f, 30f, initialTime);
            var seekList = new List<float>();
            transport.OnSeek.Subscribe(seekList.Add);
            seeks = seekList;
            return transport;
        }

        private static void Click(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }
    }
}
