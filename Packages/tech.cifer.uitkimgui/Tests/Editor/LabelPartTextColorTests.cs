using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class LabelPartTextColorTests
    {
        private LabelPart part;

        [SetUp]
        public void SetUp()
        {
            part = new LabelPart("text");
        }

        [TearDown]
        public void TearDown()
        {
            part.Dispose();
        }

        [Test]
        public void TextColorIsUndefinedByDefault()
        {
            var label = part.Root.Q<TextElement>("label");

            Assert.IsNull(part.TextColor.Value, "既定の文字色が null ではない");
            Assert.AreEqual(StyleKeyword.Null, label.style.color.keyword, "既定でインラインの色が付いている");
        }

        [Test]
        public void TextColorSetsLabelColor()
        {
            part.TextColor.Value = Color.red;

            Assert.AreEqual(Color.red, part.Root.Q<TextElement>("label").style.color.value, "指定した色がラベルに付かない");
        }

        [Test]
        public void ClearingTextColorReturnsToStyleSheetColor()
        {
            part.TextColor.Value = Color.red;
            part.TextColor.Value = null;

            Assert.AreEqual(StyleKeyword.Null, part.Root.Q<TextElement>("label").style.color.keyword, "null に戻してもインラインの色が残る");
        }
    }
}
