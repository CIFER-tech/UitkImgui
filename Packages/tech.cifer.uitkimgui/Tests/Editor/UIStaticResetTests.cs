using System.Reflection;
using NUnit.Framework;

namespace UitkImgui.Tests
{
    public sealed class UIStaticResetTests
    {
        // domain reload を止めた Play モードでは、この処理だけが前の再生の状態を消す
        [Test]
        public void ResetRestoresVisibilityAndRemovesOldSubscriptions()
        {
            var notifyCount = 0;
            UI.IsVisible.Value = false;
            UI.IsVisible.Changed += _ => notifyCount++;

            typeof(UI).GetMethod("ResetStatics", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            var isVisibleAfterReset = UI.IsVisible.Value;
            UI.IsVisible.Value = false;
            UI.IsVisible.Value = true;

            Assert.IsTrue(isVisibleAfterReset, "表示の状態が戻らない");
            Assert.AreEqual(0, notifyCount, "前の再生の購読が残っている");
        }
    }
}
