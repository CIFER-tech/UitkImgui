using System;
using System.Collections;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class GcAllocationPlayModeTests
    {
        private const int WriteCount = 1000;

        private static object sink;

        [TearDown]
        public void TearDown()
        {
            var document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
            if (document != null)
            {
                UnityEngine.Object.Destroy(document.gameObject);
            }
        }

        // 確保量は Unity のバージョンで変わるので、値は確かめず、ログに出すだけにする
        [Explicit]
        [UnityTest]
        public IEnumerator MeasureValueWrites()
        {
            var window = UI.AddGenre("Gc").AddWindow("PlayMode");
            var slider = window.AddSlider("S", 0f, 100000f, 0f);
            var floatField = window.AddFloatField("F", 0f);
            var intField = window.AddIntField("I", 0);
            var vector3 = window.AddVector3("V", Vector3.zero);
            var progress = window.AddProgressBar("P", 0f, 100000f, 0f);
            for (var frame = 0; frame < 10; frame++)
            {
                yield return null;
            }

            Measure("Control(ToString)", true, i => sink = i.ToString());
            foreach (var isInteractable in new[] { true, false })
            {
                slider.IsInteractable.Value = isInteractable;
                floatField.IsInteractable.Value = isInteractable;
                intField.IsInteractable.Value = isInteractable;
                vector3.IsInteractable.Value = isInteractable;
                progress.IsInteractable.Value = isInteractable;

                Measure("Slider", isInteractable, i => slider.Value.Value = i);
                Measure("FloatField", isInteractable, i => floatField.Value.Value = i);
                Measure("IntField", isInteractable, i => intField.Value.Value = i);
                Measure("Vector3", isInteractable, i => vector3.Value.Value = new Vector3(i, 0f, 0f));
                Measure("ProgressBar", isInteractable, i => progress.Value.Value = i);
            }
        }

        private static void Measure(string name, bool isInteractable, Action<int> write)
        {
            write(1);
            using var bytesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using var countRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count");
            var bytesBefore = bytesRecorder.CurrentValue;
            var countBefore = countRecorder.CurrentValue;
            for (var i = 2; i < WriteCount + 2; i++)
            {
                write(i);
            }
            var bytes = bytesRecorder.CurrentValue - bytesBefore;
            var count = countRecorder.CurrentValue - countBefore;
            Debug.Log($"GCPLAY {name} interactable={isInteractable} bytesPerWrite={bytes / (double)WriteCount:F1} allocsPerWrite={count / (double)WriteCount:F2}");
        }
    }
}
