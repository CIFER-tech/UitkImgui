using NUnit.Framework;
using UitkImgui.Editor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UitkImgui.Tests
{
    public sealed class InputActionInstallerTests
    {
        private InputActionAsset actions;

        [SetUp]
        public void SetUp()
        {
            actions = ScriptableObject.CreateInstance<InputActionAsset>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(actions);
        }

        [Test]
        public void AddsAllActionsToEmptyAsset()
        {
            var isChanged = InputActionInstaller.AddMissingActions(actions);

            Assert.IsTrue(isChanged);
            Assert.AreEqual("<Keyboard>/tab", BindingPath("UitkImgui/ToggleVisibility"));
            Assert.AreEqual("<Mouse>/scroll", BindingPath("UitkImgui/CurveZoom"));
            Assert.AreEqual("<Mouse>/middleButton", BindingPath("UitkImgui/CurvePan"));
        }

        [Test]
        public void KeepsBindingChangedByUser()
        {
            actions.AddActionMap("UitkImgui").AddAction("ToggleVisibility", InputActionType.Button, "<Keyboard>/f1");

            InputActionInstaller.AddMissingActions(actions);

            Assert.AreEqual(1, actions.FindAction("UitkImgui/ToggleVisibility").bindings.Count, "割り当てが足された");
            Assert.AreEqual("<Keyboard>/f1", BindingPath("UitkImgui/ToggleVisibility"));
        }

        [Test]
        public void AddsDefaultBindingToActionWithoutBinding()
        {
            actions.AddActionMap("UitkImgui").AddAction("ToggleVisibility", InputActionType.Button);

            InputActionInstaller.AddMissingActions(actions);

            Assert.AreEqual("<Keyboard>/tab", BindingPath("UitkImgui/ToggleVisibility"));
        }

        [Test]
        public void ReportsNoChangeWhenNothingIsMissing()
        {
            InputActionInstaller.AddMissingActions(actions);

            Assert.IsFalse(InputActionInstaller.AddMissingActions(actions));
        }

        [Test]
        public void ActionsWithoutUitkImguiMapAreNotAdoptable()
        {
            actions.AddActionMap("Player").AddAction("Jump", InputActionType.Button, "<Keyboard>/space");

            Assert.IsFalse(InputActionInstaller.HasUitkImguiMap(actions.ToJson()), "別用途のアセットを使ってしまう");
        }

        [Test]
        public void ActionsWithUitkImguiMapAreAdoptable()
        {
            InputActionInstaller.AddMissingActions(actions);

            Assert.IsTrue(InputActionInstaller.HasUitkImguiMap(actions.ToJson()), "UitkImgui のアセットを使わない");
        }

        private string BindingPath(string actionPath)
        {
            return actions.FindAction(actionPath, throwIfNotFound: true).bindings[0].path;
        }
    }
}
