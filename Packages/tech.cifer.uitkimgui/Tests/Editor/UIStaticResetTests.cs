using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace UitkImgui.Tests
{
    public sealed class UIStaticResetTests
    {
        // domain reload を止めた Play モードでは、この処理だけが前の再生の状態を戻す。
        // 購読は、この処理より先に登録されたものがあるので、消さない
        [Test]
        public void ResetRestoresVisibilityAndKeepsSubscriptions()
        {
            var received = new List<bool>();
            UI.IsVisible.Value = false;
            using var subscription = UI.IsVisible.Subscribe(received.Add);

            typeof(UI).GetMethod("ResetStatics", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);

            CollectionAssert.AreEqual(new[] { false, true }, received);
        }
    }
}
