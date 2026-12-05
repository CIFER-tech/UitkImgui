using NUnit.Framework;
using UitkImgui.Editor;

namespace UitkImgui.Tests
{
    public sealed class AutoEventSystemDefineTests
    {
        [TestCase("", true, "UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM")]
        [TestCase("A;B", true, "A;B;UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM")]
        [TestCase("A;UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM", true, "A;UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM")]
        [TestCase("A;UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM;B", false, "A;B")]
        [TestCase("A;B", false, "A;B")]
        public void EditsOnlyOwnSymbol(string defines, bool hasSymbol, string expected)
        {
            Assert.AreEqual(expected, AutoEventSystemDefine.WithSymbol(defines, hasSymbol));
        }
    }
}
