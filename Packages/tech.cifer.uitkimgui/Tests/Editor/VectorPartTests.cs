using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class VectorPartTests
    {
        private UIWindow window;

        [SetUp]
        public void SetUp()
        {
            window = new UIWindow("Test", "Vector", 0);
        }

        [TearDown]
        public void TearDown()
        {
            window.Dispose();
        }

        [Test]
        public void DefaultLabelsAreXyzw()
        {
            var vector = window.AddVector4("Quaternion");

            CollectionAssert.AreEqual(new[] { "X", "Y", "Z", "W" }, ReadAxisLabels(vector));
        }

        [Test]
        public void Vector2AndVector3DefaultLabelsAreXyz()
        {
            var vector2 = window.AddVector2("A");
            var vector3 = window.AddVector3("B");

            CollectionAssert.AreEqual(new[] { "X", "Y" }, ReadAxisLabels(vector2));
            CollectionAssert.AreEqual(new[] { "X", "Y", "Z" }, ReadAxisLabels(vector3));
        }

        [Test]
        public void AxisLabelsCanBeSpecified()
        {
            var vector = window.AddVector2("Size", new Vector2(1f, 2f), "Width", "Height");

            CollectionAssert.AreEqual(new[] { "Width", "Height" }, ReadAxisLabels(vector));
        }

        [Test]
        public void AxisLabelChangeUpdatesFieldDisplay()
        {
            var labelY = new ReactiveProperty<string>("Y");
            var vector = window.AddVector3("Position", Vector3.zero, "X", labelY, "Z");

            labelY.Value = "Height";

            Assert.AreEqual("Height", vector.AxisLabels[1].Value);
            CollectionAssert.AreEqual(new[] { "X", "Height", "Z" }, ReadAxisLabels(vector));
        }

        [Test]
        public void Vector4AxisLabelsCanChangeLater()
        {
            var labelW = new ReactiveProperty<string>("W");
            var vector = window.AddVector4("Quaternion", Vector4.zero, "X", "Y", "Z", labelW);

            labelW.Value = "Scalar";

            CollectionAssert.AreEqual(new[] { "X", "Y", "Z", "Scalar" }, ReadAxisLabels(vector));
        }

        [Test]
        public void Vector4CurrentListsComponents()
        {
            var vector = window.AddVector4("Quaternion", new Vector4(1f, 2f, 3f, 4f));

            Assert.AreEqual("(1, 2, 3, 4)", vector.Current.CurrentValue);
        }

        [Test]
        public void Vector4ValueWriteUpdatesUi()
        {
            var vector = window.AddVector4("Quaternion");

            vector.Value.Value = new Vector4(5f, 6f, 7f, 8f);

            Assert.AreEqual(new Vector4(5f, 6f, 7f, 8f), vector.Root.Q<Vector4Field>("input").value);
        }

        private static string[] ReadAxisLabels(UIPart vector)
        {
            var labels = new List<string>();
            foreach (var axisField in vector.Root.Q("input").Query<FloatField>().ToList())
            {
                labels.Add(axisField.label);
            }
            return labels.ToArray();
        }
    }
}
