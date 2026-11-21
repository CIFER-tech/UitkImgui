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
            UI.IsVisible.Value = true;
            uiRoot.Initialize(documentRoot);
        }

        [TearDown]
        public void TearDown()
        {
            uiRoot.StopApplyingVisibility();
            Object.DestroyImmediate(rootObject);
            UI.IsVisible.Value = true;
        }

        [Test]
        public void 既定では表示されている()
        {
            Assert.IsTrue(UI.IsVisible.Value);
            Assert.AreNotEqual(DisplayStyle.None, documentRoot.style.display.value);
        }

        [Test]
        public void IsVisible_を_false_にするとルートが非表示になる()
        {
            UI.IsVisible.Value = false;

            Assert.AreEqual(DisplayStyle.None, documentRoot.style.display.value);
        }

        [Test]
        public void IsVisible_を_true_に戻すと表示される()
        {
            UI.IsVisible.Value = false;

            UI.IsVisible.Value = true;

            Assert.AreEqual(DisplayStyle.Flex, documentRoot.style.display.value);
        }

        [Test]
        public void UIRoot_を作る前に_IsVisible_を変えても_作ったあとに反映される()
        {
            uiRoot.StopApplyingVisibility();
            Object.DestroyImmediate(rootObject);
            UI.IsVisible.Value = false;
            rootObject = new GameObject("UIRootVisibilityTests");
            uiRoot = rootObject.AddComponent<UIRoot>();
            documentRoot = new VisualElement();

            uiRoot.Initialize(documentRoot);

            Assert.AreEqual(DisplayStyle.None, documentRoot.style.display.value);
        }

        [Test]
        public void 切り替えの既定のキーは_Tab()
        {
            Assert.AreEqual("<Keyboard>/tab", UI.ToggleAction.bindings[0].path);
        }
    }
}
