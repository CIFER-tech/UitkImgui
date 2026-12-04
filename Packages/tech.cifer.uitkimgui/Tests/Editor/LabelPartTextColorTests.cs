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

            Assert.IsNull(part.TextColor.Value);
            Assert.AreEqual(StyleKeyword.Null, label.style.color.keyword);
        }

        [Test]
        public void TextColorSetsLabelColor()
        {
            part.TextColor.Value = Color.red;

            Assert.AreEqual(Color.red, part.Root.Q<TextElement>("label").style.color.value);
        }

        [Test]
        public void ClearingTextColorReturnsToStyleSheetColor()
        {
            part.TextColor.Value = Color.red;
            part.TextColor.Value = null;

            Assert.AreEqual(StyleKeyword.Null, part.Root.Q<TextElement>("label").style.color.keyword);
        }
    }
}
