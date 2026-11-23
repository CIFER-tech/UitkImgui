using NUnit.Framework;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class NumberDragManipulatorTests
    {
        private double value;

        private NumberDragManipulator CreateFloat()
        {
            return new NumberDragManipulator(() => value, delta => value += delta, false);
        }

        private NumberDragManipulator CreateInt()
        {
            return new NumberDragManipulator(() => value, delta => value += delta, true);
        }

        [SetUp]
        public void SetUp()
        {
            value = 0d;
        }

        [Test]
        public void ValueZeroChangesByPointZeroThreePerPixel()
        {
            CreateFloat().DragBy(10f, false);

            Assert.AreEqual(0.3d, value, 1e-9);
        }

        [Test]
        public void LargerValueChangesMorePerPixel()
        {
            value = 100d;

            CreateFloat().DragBy(10f, false);

            Assert.AreEqual(100d + 10d * 0.3d, value, 1e-9, "100 のとき、1px あたり 0.3 (平方根の 10 倍の 0.03) になっていない");
        }

        [Test]
        public void DragLeftDecreases()
        {
            CreateFloat().DragBy(-10f, false);

            Assert.AreEqual(-0.3d, value, 1e-9);
        }

        [Test]
        public void RightButtonDragChangesByOneTenth()
        {
            CreateFloat().DragBy(10f, true);

            Assert.AreEqual(0.03d, value, 1e-9);
        }

        [Test]
        public void IntegerAccumulatesFractionUntilOne()
        {
            var manipulator = CreateInt();

            manipulator.DragBy(10f, false);
            manipulator.DragBy(10f, false);
            manipulator.DragBy(10f, false);
            Assert.AreEqual(0d, value, "0.9 のぶんで、整数が動いた");

            manipulator.DragBy(10f, false);

            Assert.AreEqual(1d, value, "合計が 1.2 になっても、整数が 1 動かない");
        }

        [Test]
        public void IntegerFieldDoesNotWrapNegativeBeyondIntMax()
        {
            var field = new IntegerField { value = int.MaxValue - 1 };

            NumberDragManipulator.ForInt(field).DragBy(1000f, false);

            Assert.AreEqual(int.MaxValue, field.value, "上限を超えて、負の数に回り込んだ");
        }

        [Test]
        public void IntegerFractionsCancelWhenDraggedBack()
        {
            var manipulator = CreateInt();

            manipulator.DragBy(10f, false);
            manipulator.DragBy(-10f, false);

            Assert.AreEqual(0d, value);
        }
    }
}
