using NUnit.Framework;
using UnityEngine;

namespace UitkImgui.Tests
{
    public sealed class AnimationCurvePartTests
    {
        [Test]
        public void CurrentShowsKeyCount()
        {
            using var window = new UIWindow("Test", "Curve", 0);

            var part = window.AddAnimationCurve("Curve", AnimationCurve.Linear(0f, 0f, 1f, 1f));

            Assert.AreEqual("2 keys", part.Current.CurrentValue);
        }

        [Test]
        public void RefreshUpdatesCurrentAfterMutatingSameCurve()
        {
            using var window = new UIWindow("Test", "Curve", 0);
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            var part = window.AddAnimationCurve("Curve", curve);

            curve.AddKey(0.5f, 2f);
            part.Refresh();

            Assert.AreEqual("3 keys", part.Current.CurrentValue);
        }

        [Test]
        public void CurrentUpdatesWhenValueGetsNewCurve()
        {
            using var window = new UIWindow("Test", "Curve", 0);
            var part = window.AddAnimationCurve("Curve", AnimationCurve.Linear(0f, 0f, 1f, 1f));

            part.Value.Value = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));

            Assert.AreEqual("3 keys", part.Current.CurrentValue);
        }

        [Test]
        public void CurrentIsZeroKeysForNullCurve()
        {
            using var window = new UIWindow("Test", "Curve", 0);

            var part = window.AddAnimationCurve("Curve");

            Assert.AreEqual("0 keys", part.Current.CurrentValue);
        }
    }
}
