using NUnit.Framework;
using UnityEngine;

namespace UitkImgui.Tests
{
    public sealed class CurveKeyEditingTests
    {
        [Test]
        public void MoveKeyDoesNotMutateOriginalCurve()
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            CurveKeyEditing.MoveKey(curve, 1, 2f, 5f, out _);

            Assert.AreEqual(1f, curve[1].time, "元のカーブの time");
            Assert.AreEqual(1f, curve[1].value, "元のカーブの value");
        }

        [Test]
        public void MoveKeyPastNeighborSwapsIndex()
        {
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f), new Keyframe(2f, 2f));

            var moved = CurveKeyEditing.MoveKey(curve, 0, 1.5f, 7f, out var newIndex);

            Assert.AreEqual(1, newIndex, "新しい番号");
            Assert.AreEqual(7f, moved[1].value, "動かしたキーの value");
        }

        [Test]
        public void MoveKeyOntoNeighborTimeChangesOnlyValue()
        {
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f), new Keyframe(2f, 2f));

            var moved = CurveKeyEditing.MoveKey(curve, 1, 2f, 5f, out var newIndex);

            Assert.AreEqual(1, newIndex, "番号");
            Assert.AreEqual(1f, moved[1].time, "time");
            Assert.AreEqual(5f, moved[1].value, "value");
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void MoveKeyIgnoresNonFiniteTimeAndValue(float nonFinite)
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 2f);

            var moved = CurveKeyEditing.MoveKey(curve, 1, nonFinite, nonFinite, out _);

            Assert.AreEqual(1f, moved[1].time, "time");
            Assert.AreEqual(2f, moved[1].value, "value");
        }

        [Test]
        public void AddKeyAddsAtGivenTimeAndValue()
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            var added = CurveKeyEditing.AddKey(curve, 0.5f, 0.9f, out var newIndex);

            Assert.AreEqual(3, added.length, "キーの数");
            Assert.AreEqual(1, newIndex, "新しい番号");
            Assert.AreEqual(0.5f, added[1].time, 1e-4f, "足したキーの time");
            Assert.AreEqual(0.9f, added[1].value, 1e-4f, "カーブの上の値 (0.5) ではなく、指定した value");
        }

        [Test]
        public void AddKeyAtExistingTimeReturnsNegativeIndex()
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            var added = CurveKeyEditing.AddKey(curve, 1f, 0f, out var newIndex);

            Assert.AreEqual(2, added.length, "キーの数");
            Assert.Less(newIndex, 0, "newIndex");
        }

        [Test]
        public void AddKeyRejectsTimeTooCloseToOtherKeys()
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            var added = CurveKeyEditing.AddKey(curve, 1e-5f, 0.5f, out var newIndex);

            Assert.AreEqual(2, added.length, "キーの数");
            Assert.Less(newIndex, 0, "newIndex");
        }

        [TestCase(float.NaN, 0.5f)]
        [TestCase(0.5f, float.NaN)]
        [TestCase(float.PositiveInfinity, 0.5f)]
        public void AddKeyRejectsNonFiniteTimeAndValue(float time, float value)
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            var added = CurveKeyEditing.AddKey(curve, time, value, out var newIndex);

            Assert.AreEqual(2, added.length, "キーの数");
            Assert.Less(newIndex, 0, "newIndex");
        }

        [Test]
        public void RemoveKeyDecreasesKeyCount()
        {
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f), new Keyframe(2f, 2f));

            var removed = CurveKeyEditing.RemoveKey(curve, 1);

            Assert.AreEqual(2, removed.length);
        }

        [Test]
        public void CanRemoveKeyIsTrueOnlyWithThreeOrMoreKeys()
        {
            var twoKeys = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            var threeKeys = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f), new Keyframe(2f, 2f));

            Assert.IsFalse(CurveKeyEditing.CanRemoveKey(twoKeys), "2 キー");
            Assert.IsTrue(CurveKeyEditing.CanRemoveKey(threeKeys), "3 キー");
        }

        [Test]
        public void RemoveKeyKeepsAtLeastTwoKeys()
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            var removed = CurveKeyEditing.RemoveKey(curve, 0);

            Assert.AreEqual(2, removed.length);
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void SetTangentIgnoresNonFiniteSlope(float nonFinite)
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            var beforeOutTangent = curve[0].outTangent;

            var edited = CurveKeyEditing.SetTangent(curve, 0, CurveTangentSide.Out, nonFinite, true);

            Assert.AreEqual(beforeOutTangent, edited[0].outTangent);
        }

        [Test]
        public void SetTangentLinkedSetsBothSides()
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            var edited = CurveKeyEditing.SetTangent(curve, 0, CurveTangentSide.Out, 3f, true);

            Assert.AreEqual(3f, edited[0].outTangent, "出る側");
            Assert.AreEqual(3f, edited[0].inTangent, "入る側");
        }

        [Test]
        public void SetTangentUnlinkedKeepsOtherSide()
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            var beforeInTangent = curve[1].inTangent;

            var edited = CurveKeyEditing.SetTangent(curve, 1, CurveTangentSide.Out, 3f, false);

            Assert.AreEqual(3f, edited[1].outTangent, "出る側");
            Assert.AreEqual(beforeInTangent, edited[1].inTangent, "入る側");
        }
    }
}
