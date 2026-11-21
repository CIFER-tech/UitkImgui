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
        public void 値が_0_のとき_1px_あたり_0_03_変わる()
        {
            CreateFloat().DragBy(10f, false);

            Assert.AreEqual(0.3d, value, 1e-9);
        }

        [Test]
        public void 値が大きいほど_1px_あたりの変化が大きい()
        {
            value = 100d;

            CreateFloat().DragBy(10f, false);

            Assert.AreEqual(100d + 10d * 0.3d, value, 1e-9, "100 のとき、1px あたり 0.3 (平方根の 10 倍の 0.03) になっていない");
        }

        [Test]
        public void 左へドラッグすると_減る()
        {
            CreateFloat().DragBy(-10f, false);

            Assert.AreEqual(-0.3d, value, 1e-9);
        }

        [Test]
        public void 右クリックのドラッグは_10_分の_1_の量で変わる()
        {
            CreateFloat().DragBy(10f, true);

            Assert.AreEqual(0.03d, value, 1e-9);
        }

        [Test]
        public void 整数は_1_に届くまで端数をためる()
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
        public void 整数の欄は_int_の上限を超えても_負の数へ回り込まない()
        {
            var field = new IntegerField { value = int.MaxValue - 1 };

            NumberDragManipulator.ForInt(field).DragBy(1000f, false);

            Assert.AreEqual(int.MaxValue, field.value, "上限を超えて、負の数に回り込んだ");
        }

        [Test]
        public void 整数の端数は_戻しても打ち消し合う()
        {
            var manipulator = CreateInt();

            manipulator.DragBy(10f, false);
            manipulator.DragBy(-10f, false);

            Assert.AreEqual(0d, value);
        }
    }
}
