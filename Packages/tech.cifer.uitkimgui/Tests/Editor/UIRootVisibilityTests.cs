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
        public void VisibleByDefault()
        {
            Assert.IsTrue(UI.IsVisible.Value);
            Assert.AreNotEqual(DisplayStyle.None, documentRoot.style.display.value);
        }

        [Test]
        public void IsVisibleFalseHidesRoot()
        {
            UI.IsVisible.Value = false;

            Assert.AreEqual(DisplayStyle.None, documentRoot.style.display.value);
        }

        [Test]
        public void IsVisibleTrueShowsRootAgain()
        {
            UI.IsVisible.Value = false;

            UI.IsVisible.Value = true;

            Assert.AreEqual(DisplayStyle.Flex, documentRoot.style.display.value);
        }

        [Test]
        public void IsVisibleChangedBeforeRootCreationApplies()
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
        public void ToggleActionDefaultKeyIsTab()
        {
            Assert.AreEqual("<Keyboard>/tab", UI.ToggleAction.bindings[0].path);
        }
    }
}
