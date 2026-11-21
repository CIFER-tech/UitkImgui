using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui.Tests
{
    public sealed class UIRootVisibilityTests
    {
        private GameObject rootObject;
        private UIRoot uiRoot;
        private VisualElement documentRoot;

        [SetUp]
        public void SetUp()
        {
            rootObject = new GameObject("UIRootVisibilityTests");
            uiRoot = rootObject.AddComponent<UIRoot>();
            documentRoot = new VisualElement();
            uiRoot.Initialize(documentRoot);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(rootObject);
        }

        [Test]
        public void 既定では表示されている()
        {
            Assert.IsTrue(uiRoot.IsVisible.Value);
            Assert.AreNotEqual(DisplayStyle.None, documentRoot.style.display.value);
        }

        [Test]
        public void IsVisible_を_false_にするとルートが非表示になる()
        {
            uiRoot.IsVisible.Value = false;

            Assert.AreEqual(DisplayStyle.None, documentRoot.style.display.value);
        }

        [Test]
        public void IsVisible_を_true_に戻すと表示される()
        {
            uiRoot.IsVisible.Value = false;

            uiRoot.IsVisible.Value = true;

            Assert.AreEqual(DisplayStyle.Flex, documentRoot.style.display.value);
        }

        [Test]
        public void 切り替えの既定のキーは_Tab()
        {
            Assert.AreEqual("<Keyboard>/tab", uiRoot.ToggleAction.bindings[0].path);
        }
    }
}
