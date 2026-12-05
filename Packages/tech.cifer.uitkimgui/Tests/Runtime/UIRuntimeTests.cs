using System.Collections;
using System.Collections.Generic;
using System.Linq;
#if !UNITY_2023_2_OR_NEWER
using System.Reflection;
#endif
using NUnit.Framework;
using UnityEngine;
#if !UNITY_2023_2_OR_NEWER && UITKIMGUI_UGUI
using UnityEngine.EventSystems;
#endif
using UnityEngine.InputSystem;
#if !UNITY_2023_2_OR_NEWER && UITKIMGUI_UGUI
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Exception = System.Exception;
using ObjectDisposedException = System.ObjectDisposedException;

namespace UitkImgui.Tests
{
    public sealed class UIRuntimeTests
    {
        private readonly List<InputDevice> addedDevices = new();
        private InputSettings.BackgroundBehavior originalBackgroundBehavior;
        private float originalMouseWheelScrollSize;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode originalEditorInputBehavior;
#endif

        [SetUp]
        public void SetUp()
        {
            originalMouseWheelScrollSize = UI.MouseWheelScrollSize.Value;
            // Editor や Game ビューが前面にないとき、キーボードの入力が捨てられ、テストでキーを押せない
            originalBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            originalEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        }

        [TearDown]
        public void TearDown()
        {
            // 失敗したテストの仮想デバイスや、上書きした割り当てが、次のテストへ残らないようにする
            foreach (var device in addedDevices)
            {
                InputSystem.RemoveDevice(device);
            }
            addedDevices.Clear();
            UI.ToggleAction.RemoveAllBindingOverrides();
            UI.IsVisible.Value = true;
            UI.MouseWheelScrollSize.Value = originalMouseWheelScrollSize;
            InputSystem.settings.backgroundBehavior = originalBackgroundBehavior;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = originalEditorInputBehavior;
#endif
            // UI.AddGenre が作った DontDestroyOnLoad の GameObject を、次のテストへ持ち越さない
            var document = Object.FindAnyObjectByType<UIDocument>();
            if (document != null)
            {
                Object.Destroy(document.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator SetDefaultVisibleKeepsVisibilityChosenByButtons()
        {
            UI.AddGenre("Smoke").AddWindow("Window");
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            // UIGenre.AddWindow の窓は開閉が保存され、次の実行では開閉が決まった状態で作られるので、保存しない窓を使う
            var toggledWindowName = "Toggled";
            using var closedWindow = new UIWindow("DefaultVisible", "Closed", 0);
            using var toggledWindow = new UIWindow("DefaultVisible", toggledWindowName, 1);
            using var tabs = new GenreTabs();
            using var genre = new UIGenre(null, "DefaultVisible", 0);
            tabs.Add(genre);
            tabs.Add(genre, closedWindow);
            tabs.Add(genre, toggledWindow);
            root.Add(closedWindow.Root);
            root.Add(tabs.Root);
            tabs.ToggleSelection(genre);
            yield return null;

            Submit(closedWindow.Root.Q<Button>("close"));
            Submit(root.Query<Button>(className: "uitkimgui-tabs__window-button").Where(button => button.text == toggledWindowName).First());
            yield return null;
            closedWindow.SetDefaultVisible(true);
            toggledWindow.SetDefaultVisible(true);

            Assert.IsFalse(closedWindow.IsVisible.Value, "x で閉じた窓が、既定の開閉で開いた");
            Assert.IsFalse(toggledWindow.IsVisible.Value, "帯のボタンで閉じた窓が、既定の開閉で開いた");
        }

        [Test]
        public void AddWindowWhileSameWindowIsDisposingCreatesNewWindow()
        {
            var window = UI.AddGenre("Smoke").AddWindow("Recreated");
            UIWindow recreated = null;
            var awaiter = window.AddButton("Run").OnClickAsync().GetAwaiter();
            awaiter.OnCompleted(() => recreated = UI.AddGenre("Smoke").AddWindow("Recreated"));

            window.Dispose();

            Assert.AreNotSame(window, recreated, "破棄中の窓が返った");
            Assert.AreSame(recreated, UI.AddGenre("Smoke").AddWindow("Recreated"), "作り直した窓が、一覧から外れた");
        }

        [Test]
        public void AddGenreWhileUIRootIsDestroyingThrows()
        {
            var window = UI.AddGenre("Smoke").AddWindow("Destroyed");
            Exception thrown = null;
            var awaiter = window.AddButton("Run").OnClickAsync().GetAwaiter();
            awaiter.OnCompleted(() => thrown = Assert.Catch(() => UI.AddGenre("Smoke")));

            Object.DestroyImmediate(Object.FindAnyObjectByType<UIDocument>().gameObject);

            Assert.IsInstanceOf<ObjectDisposedException>(thrown, "破棄中の UIRoot にジャンルを足せる");
        }

        [Test]
        public void AddWindowWhileUIRootIsDestroyingThrows()
        {
            var window = UI.AddGenre("Smoke").AddWindow("Destroyed");
            // 先に作ったジャンルから破棄されるので、このジャンルは通知の時点で破棄されていない
            var remainingGenre = UI.AddGenre("Remaining");
            remainingGenre.AddWindow("Existing");
            Exception thrown = null;
            var awaiter = window.AddButton("Run").OnClickAsync().GetAwaiter();
            Exception thrownForExisting = null;
            awaiter.OnCompleted(() =>
            {
                thrown = Assert.Catch(() => remainingGenre.AddWindow("Added"));
                thrownForExisting = Assert.Catch(() => remainingGenre.AddWindow("Existing"));
            });

            Object.DestroyImmediate(Object.FindAnyObjectByType<UIDocument>().gameObject);

            Assert.IsInstanceOf<ObjectDisposedException>(thrown, "破棄中の UIRoot に窓を足せる");
            Assert.IsInstanceOf<ObjectDisposedException>(thrownForExisting, "破棄中の UIRoot から既存の窓が返る");
        }

        [Test]
        public void SameNameReturnsSameInstanceAndKeepsOrder()
        {
            var genre = UI.AddGenre("Smoke", 1);
            var window = genre.AddWindow("Same", 2);

            Assert.AreSame(genre, UI.AddGenre("Smoke", 3), "同じ名前のジャンルが別になった");
            Assert.AreSame(window, genre.AddWindow("Same", 4), "同じ名前の窓が別になった");
            Assert.AreEqual(1, genre.Order.Value, "2 回目の order でジャンルが変わった");
            Assert.AreEqual(2, window.Order.Value, "2 回目の order で窓が変わった");
        }

        [Test]
        public void DisposingGenreDisposesWindowsAndAllowsRecreation()
        {
            var genre = UI.AddGenre("Disposed");
            var window = genre.AddWindow("Window");

            genre.Dispose();

            Assert.IsTrue(window.IsDisposed, "ジャンルの窓が残る");
            Assert.Throws<ObjectDisposedException>(() => genre.AddWindow("Window"), "破棄したジャンルに窓を足せる");
            Assert.AreNotSame(genre, UI.AddGenre("Disposed"), "破棄したジャンルが返った");
        }

        private static void Submit(VisualElement target)
        {
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = target;
                target.SendEvent(submit);
            }
        }

        [UnityTest]
        public IEnumerator AddWindowCreatesLaidOutWindow()
        {
            var window = UI.AddGenre("Smoke").AddWindow("Window");
            window.AddLabel("日本語のラベル");
            window.AddSlider("Value", 0f, 1f, 0.5f);

            yield return null;
            yield return null;

            Assert.AreEqual(280f, window.Root.layout.width, "ウィンドウがレイアウトされていない");
            var document = Object.FindAnyObjectByType<UIDocument>();
            var panelRoot = document.rootVisualElement.panel.visualTree;
            Assert.IsTrue(
                panelRoot.styleSheets.Contains(PackageResources.Load<StyleSheet>("UitkImgui.Popup")),
                "ドロップダウンの一覧のスタイルが、パネルに足されていない");
            var panelSettings = document.panelSettings;
            Assert.IsNotNull(panelSettings.textSettings.defaultFontAsset, "既定のフォントが設定されていない");
        }

        [UnityTest]
        public IEnumerator LogScrollsToEndWhileLinesKeepComing()
        {
            var window = UI.AddGenre("Smoke").AddWindow("Log");
            var log = window.AddLog(100);
            yield return null;
            yield return null;

            for (var i = 0; i < 60; i++)
            {
                log.Add("line " + i);
                yield return null;
            }
            yield return null;

            var scroll = log.Root.Q<ScrollView>("scroll");
            var bottomOffset = scroll.contentContainer.layout.height - scroll.contentViewport.layout.height;
            Assert.Greater(bottomOffset, 0f, "行が表示領域に収まっていて、スクロールの検証にならない");
            Assert.AreEqual(bottomOffset, scroll.scrollOffset.y, 1f, "最新の行まで、スクロールが届いていない");
        }

        [UnityTest]
        public IEnumerator GenreButtonHeightMatchesRotatedTextLength()
        {
            var window = UI.AddGenre("LongGenreName").AddWindow("Window");
            yield return null;
            yield return null;
            yield return null;

            var document = Object.FindAnyObjectByType<UIDocument>();
            var genreButton = document.rootVisualElement.Q<VisualElement>(className: "uitkimgui-tabs__genre");
            Assert.Greater(genreButton.layout.height, 60f, "ジャンルのボタンが、文字の長さに合わせて伸びていない");
            Assert.GreaterOrEqual(window.Root.worldBound.y, document.rootVisualElement.Q("status-bar").layout.height, "窓が上の帯に重なっている");
        }

        [UnityTest]
        public IEnumerator ToggleKeyHidesUiAndPressingAgainRestoresIt()
        {
            UI.AddGenre("Key").AddWindow("Window");
            var documentRoot = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var keyboard = AddDevice<Keyboard>();
            yield return null;

            yield return PressAndRelease(keyboard, Key.Tab);
            Assert.AreEqual(DisplayStyle.None, documentRoot.style.display.value, "Tab で UI が隠れない");

            yield return PressAndRelease(keyboard, Key.Tab);
            Assert.AreEqual(DisplayStyle.Flex, documentRoot.style.display.value, "もう一度 Tab を押しても、UI が戻らない");
        }

        [UnityTest]
        public IEnumerator OverridingBindingTogglesWithOtherKey()
        {
            UI.AddGenre("Key").AddWindow("Rebind");
            UI.ToggleAction.ApplyBindingOverride("<Keyboard>/f1");
            var documentRoot = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var keyboard = AddDevice<Keyboard>();
            yield return null;

            yield return PressAndRelease(keyboard, Key.Tab);
            Assert.AreNotEqual(DisplayStyle.None, documentRoot.style.display.value, "上書きしたのに、Tab で隠れた");

            yield return PressAndRelease(keyboard, Key.F1);
            Assert.AreEqual(DisplayStyle.None, documentRoot.style.display.value, "上書きしたキーで隠れない");
        }

        [UnityTest]
        public IEnumerator CloseButtonCanBePressedWithInputSystemMouse()
        {
            var window = UI.AddGenre("Mouse").AddWindow("Window");
            var mouse = AddDevice<Mouse>();
            yield return null;
            yield return null;

            var closeButton = window.Root.Q<Button>("close");
            var center = closeButton.worldBound.center;
            // パネルの原点は左上で、画面の原点は左下
            var screenPosition = new Vector2(center.x, Screen.height - center.y);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPosition });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPosition }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPosition });
            yield return null;
            yield return null;

            Assert.IsFalse(window.IsVisible.Value, "Input System のマウスの入力が、UI Toolkit に届いていない");
        }

        [UnityTest]
        public IEnumerator AfterHidingKeyRestoresEvenIfInputFieldKeepsFocus()
        {
            var window = UI.AddGenre("Key").AddWindow("Hidden");
            var textField = window.AddTextField("Name", "Camera");
            var documentRoot = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var keyboard = AddDevice<Keyboard>();
            yield return null;
            yield return null;
            textField.Root.Q<TextField>("input").Focus();
            UI.IsVisible.Value = false;
            yield return null;

            yield return PressAndRelease(keyboard, Key.Tab);

            Assert.AreNotEqual(DisplayStyle.None, documentRoot.style.display.value, "隠れているのに、キーで戻らない");
        }

        [UnityTest]
        public IEnumerator HidingBlursFocusedInputField()
        {
            var window = UI.AddGenre("Key").AddWindow("Blur");
            var textField = window.AddTextField("Name", "Camera");
            yield return null;
            yield return null;
            var input = textField.Root.Q<TextField>("input");
            input.Focus();

            UI.IsVisible.Value = false;

            Assert.IsNull(input.panel.focusController.focusedElement, "隠したのに、入力欄にフォーカスが残っている");
        }

        [UnityTest]
        public IEnumerator ToggleKeyDoesNotHideWhileTypingText()
        {
            var window = UI.AddGenre("Key").AddWindow("Typing");
            var textField = window.AddTextField("Name", "Camera");
            var documentRoot = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var keyboard = AddDevice<Keyboard>();
            yield return null;
            yield return null;
            textField.Root.Q<TextField>("input").Focus();
            yield return null;

            yield return PressAndRelease(keyboard, Key.Tab);

            Assert.AreNotEqual(DisplayStyle.None, documentRoot.style.display.value, "文字の入力中に、UI が隠れた");
        }

        [UnityTest]
        public IEnumerator NumberFieldIncreasesWithLeftButtonDragAndByOneTenthWithRightButtonDrag()
        {
            var window = UI.AddGenre("Drag").AddWindow("Window");
            var leftPart = window.AddFloatField("Left", 0f);
            var rightPart = window.AddFloatField("Right", 0f);
            yield return null;
            yield return null;

            yield return Drag(leftPart.Root.Q<FloatField>("input"), 100f, button: 0);
            yield return Drag(rightPart.Root.Q<FloatField>("input"), 100f, button: 1);

            Assert.AreEqual(3f, leftPart.Value.Value, 0.01f, "左ドラッグの量");
            Assert.AreEqual(0.3f, rightPart.Value.Value, 0.01f, "右ドラッグの量が、左の 1/10 になっていない");
        }

        [UnityTest]
        public IEnumerator ReleasingWithoutMovingKeepsValue()
        {
            var window = UI.AddGenre("Drag").AddWindow("Click");
            var part = window.AddIntField("Count", 5);
            yield return null;
            yield return null;

            yield return Drag(part.Root.Q<IntegerField>("input"), 0f, button: 0);

            Assert.AreEqual(5, part.Value.Value, "クリックだけで値が変わった");
        }

#if !UNITY_2023_2_OR_NEWER && UITKIMGUI_UGUI && UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM
        [UnityTest]
        public IEnumerator CreatesNoEventSystemWhenDisabled()
        {
            UI.AddGenre("Camera").AddWindow("Exposure");
            yield return null;
            yield return null;

            Assert.IsEmpty(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None), "止めたのに、EventSystem が作られた");
        }
#endif

#if !UNITY_2023_2_OR_NEWER && UITKIMGUI_UGUI && !UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM
        [UnityTest]
        public IEnumerator CreatesEventSystemWhenSceneHasNone()
        {
            yield return null;

            UI.AddGenre("EventSystem").AddWindow("Created");
            yield return null;

            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, "EventSystem が作られていない");
        }

        [UnityTest]
        public IEnumerator DoesNotAddEventSystemWhenSceneHasOne()
        {
            yield return null;
            var userEventSystem = new GameObject("UserEventSystem").AddComponent<EventSystem>();

            UI.AddGenre("EventSystem").AddWindow("Existing");
            yield return null;

            var eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            Object.Destroy(userEventSystem.gameObject);
            Assert.AreEqual(1, eventSystems.Length, "EventSystem が足された");
        }

        [UnityTest]
        public IEnumerator RestoresDefaultActionsDisposedByShortLivedModule()
        {
            yield return null;
            UI.AddGenre("EventSystem").AddWindow("ShortLived");
            yield return null;
            var ownModule = Object.FindAnyObjectByType<InputSystemUIInputModule>();

            var userObject = new GameObject("ShortLivedEventSystem");
            userObject.AddComponent<EventSystem>();
            userObject.AddComponent<InputSystemUIInputModule>();
            Object.DestroyImmediate(userObject);
            yield return null;
            yield return null;

            Assert.IsTrue(ownModule.actionsAsset != null && ownModule.point.action.enabled, "UitkImgui の入力モジュールの既定のアクションが破棄されたまま");
        }

        [UnityTest]
        public IEnumerator KeepsCustomActionsSharedWithOwnModule()
        {
            yield return null;
            UI.AddGenre("EventSystem").AddWindow("CustomActions");
            yield return null;
            var customActions = ScriptableObject.CreateInstance<InputActionAsset>();
            Object.FindAnyObjectByType<InputSystemUIInputModule>().actionsAsset = customActions;

            var userObject = new GameObject("UserEventSystem");
            userObject.AddComponent<EventSystem>();
            var userModule = userObject.AddComponent<InputSystemUIInputModule>();
            userModule.actionsAsset = customActions;
            yield return null;
            yield return null;

            var isKept = userModule.actionsAsset == customActions;
            Object.Destroy(userObject);
            Object.Destroy(customActions);
            Assert.IsTrue(isKept, "利用側の独自のアクションが、既定のものに置き換わった");
        }

        [UnityTest]
        public IEnumerator KeepsIndividualActionsSetOnOwnModule()
        {
            yield return null;
            UI.AddGenre("EventSystem").AddWindow("IndividualActions");
            yield return null;
            var customActions = ScriptableObject.CreateInstance<InputActionAsset>();
            var customPoint = InputActionReference.Create(
                customActions.AddActionMap("Custom").AddAction("Point", InputActionType.PassThrough, "<Pointer>/position"));
            var ownModule = Object.FindAnyObjectByType<InputSystemUIInputModule>();
            ownModule.actionsAsset = null;
            ownModule.point = customPoint;
            yield return null;
            yield return null;

            var isKept = ownModule.point == customPoint;
            Object.Destroy(customPoint);
            Object.Destroy(customActions);
            Assert.IsTrue(isKept, "利用側が個別に入れたアクションが、既定のものに置き換わった");
        }

        [UnityTest]
        public IEnumerator RestoresUserModuleWhenOwnEventSystemIsDestroyed()
        {
            yield return null;
            UI.AddGenre("EventSystem").AddWindow("DestroyedByUser");
            yield return null;
            var ownObject = Object.FindAnyObjectByType<InputSystemUIInputModule>().gameObject;

            var userObject = new GameObject("UserEventSystem");
            userObject.AddComponent<EventSystem>();
            var userModule = userObject.AddComponent<InputSystemUIInputModule>();
            Object.DestroyImmediate(ownObject);
            yield return null;
            yield return null;

            var hasPointAction = userModule.actionsAsset != null && userModule.point.action.enabled;
            Object.Destroy(userObject);
            Assert.IsTrue(hasPointAction, "利用側の入力モジュールの既定のアクションが破棄されたまま");
        }

        [UnityTest]
        public IEnumerator KeepsInactivePanelRaycasterPlacedByUser()
        {
            yield return null;
            var userObject = new GameObject("UserRaycaster");
            userObject.SetActive(false);
            userObject.AddComponent<PanelRaycaster>();

            UI.AddGenre("EventSystem").AddWindow("UserRaycaster");
            yield return null;

            var isKept = userObject != null;
            Object.Destroy(userObject);
            Assert.IsTrue(isKept, "利用側の GameObject が破棄された");
        }

        [UnityTest]
        public IEnumerator KeepsClickableWhenUserEventSystemIsDeactivated()
        {
            yield return null;
            UI.AddGenre("EventSystem").AddWindow("Deactivated");
            yield return null;
            var userObject = new GameObject("UserEventSystem");
            userObject.AddComponent<EventSystem>();
            yield return null;
            yield return null;

            userObject.SetActive(false);
            yield return null;
            yield return null;

            var panelRaycasterCount = Object.FindObjectsByType<PanelRaycaster>(FindObjectsSortMode.None).Length;
            Object.Destroy(userObject);
            Assert.AreEqual(1, panelRaycasterCount, "窓がクリックを受ける PanelRaycaster がない");
        }

        [UnityTest]
        public IEnumerator KeepsOwnInputModuleDisabledByUser()
        {
            yield return null;
            UI.AddGenre("EventSystem").AddWindow("Disabled");
            yield return null;
            var ownModule = Object.FindAnyObjectByType<InputSystemUIInputModule>();

            ownModule.enabled = false;
            yield return null;
            yield return null;

            var isEnabled = ownModule.enabled;
            ownModule.enabled = true;
            Assert.IsFalse(isEnabled, "利用側が無効にした入力モジュールが、有効に戻された");
        }

        [UnityTest]
        public IEnumerator SwitchesToUserEventSystemAfterOwnInputModuleIsRemoved()
        {
            yield return null;
            UI.AddGenre("EventSystem").AddWindow("ModuleRemoved");
            yield return null;
            Object.Destroy(Object.FindAnyObjectByType<InputSystemUIInputModule>());
            yield return null;
            yield return null;

            var userEventSystem = new GameObject("UserEventSystem").AddComponent<EventSystem>();
            yield return null;
            yield return null;

            var eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            Object.Destroy(userEventSystem.gameObject);
            CollectionAssert.AreEqual(new[] { userEventSystem }, eventSystems, "UitkImgui の EventSystem が残った");
        }

        [UnityTest]
        public IEnumerator KeepsClickableWhenOneOfTwoUserEventSystemsIsDestroyed()
        {
            yield return null;
            var first = new GameObject("FirstUserEventSystem");
            first.AddComponent<EventSystem>();
            UI.AddGenre("EventSystem").AddWindow("TwoToOne");
            yield return null;
            yield return null;
            var second = new GameObject("SecondUserEventSystem");
            second.AddComponent<EventSystem>();
            yield return null;
            yield return null;

            Object.Destroy(first);
            yield return null;
            yield return null;

            var panelRaycasterCount = Object.FindObjectsByType<PanelRaycaster>(FindObjectsSortMode.None).Length;
            Object.Destroy(second);
            Assert.AreEqual(1, panelRaycasterCount, "窓がクリックを受ける PanelRaycaster がない");
        }

        [UnityTest]
        public IEnumerator CreatesEventSystemWhenDisabledUserEventSystemIsDestroyed()
        {
            yield return null;
            var userEventSystem = new GameObject("UserEventSystem").AddComponent<EventSystem>();
            UI.AddGenre("EventSystem").AddWindow("DisabledThenDestroyed");
            yield return null;
            userEventSystem.enabled = false;
            yield return null;
            yield return null;

            Object.Destroy(userEventSystem.gameObject);
            yield return null;
            yield return null;

            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, "代わりの EventSystem が作られていない");
        }

        [UnityTest]
        public IEnumerator RestoresPanelRaycasterBesideUserRaycaster()
        {
            yield return null;
            var userRaycaster = new GameObject("UserRaycaster").AddComponent<PanelRaycaster>();
            UI.AddGenre("EventSystem").AddWindow("BesideRaycaster");
            yield return null;
            yield return null;

            var userEventSystem = new GameObject("UserEventSystem").AddComponent<EventSystem>();
            yield return null;
            yield return null;

            var panelObjectCount = userEventSystem.GetComponentsInChildren<PanelRaycaster>().Length;
            Object.Destroy(userEventSystem.gameObject);
            Object.Destroy(userRaycaster.gameObject);
            Assert.AreEqual(1, panelObjectCount, "UitkImgui のパネル用の PanelRaycaster がない");
        }

        [UnityTest]
        public IEnumerator RemovesOwnEventSystemWhenAnotherAppearsLater()
        {
            yield return null;
            UI.AddGenre("EventSystem").AddWindow("Later");
            yield return null;

            var userEventSystem = new GameObject("UserEventSystem").AddComponent<EventSystem>();
            var userModule = userEventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            var secondModule = new GameObject("SecondUserEventSystem").AddComponent<InputSystemUIInputModule>();
            yield return null;
            yield return null;

            var eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            var panelRaycasterCount = Object.FindObjectsByType<PanelRaycaster>(FindObjectsSortMode.None).Length;
            var hasPointAction = userModule.actionsAsset != null && userModule.point.action.enabled;
            var hasSecondPointAction = secondModule.actionsAsset != null && secondModule.point.action.enabled;
            Object.Destroy(userEventSystem.gameObject);
            Object.Destroy(secondModule.gameObject);
            Assert.IsTrue(eventSystems.All(eventSystem => eventSystem.name.EndsWith("UserEventSystem")), "UitkImgui の EventSystem が残った");
            Assert.AreEqual(1, panelRaycasterCount, "窓がクリックを受ける PanelRaycaster がない");
            Assert.IsTrue(hasPointAction, "利用側の入力モジュールの既定のアクションが破棄された");
            Assert.IsTrue(hasSecondPointAction, "2 つ目の入力モジュールの既定のアクションが破棄された");
        }
#endif

        [UnityTest]
        public IEnumerator StatusBarPartsFitInOneRow()
        {
            var statusBar = UI.StatusBar;
            var names = new[] { "A", "B" };
            var curve = statusBar.AddAnimationCurve("Curve", AnimationCurve.Linear(0f, 0f, 1f, 1f));
            var image = statusBar.AddImage("Image", Texture2D.whiteTexture);
            var range = statusBar.AddRangeSlider("Range", 0f, 10f, new Vector2(2f, 8f));
            var color = statusBar.AddColor("Color", Color.cyan);
            var transport = statusBar.AddTransport(10f, 30f);
            var vector = statusBar.AddVector3("Vector3", Vector3.one);
            var foldout = statusBar.AddFoldout("Foldout");
            foldout.AddLabel("Inside");
            var parts = new UIPart[]
            {
                curve, image, range, color, transport, vector, foldout,
                statusBar.AddTextField("Text", "Camera"),
                statusBar.AddIntField("Int", 1),
                statusBar.AddSlider("Slider", 0f, 100f, 40f),
                statusBar.AddDropdown("Dropdown", names),
                statusBar.AddMultiDropdown("Multi Dropdown", names),
                statusBar.AddButtonRow(names),
                statusBar.AddRadio("Radio", names),
                statusBar.AddMultiToggle("Toggles", names),
                statusBar.AddSpace(),
                statusBar.AddSeparator(),
            };
            var log = statusBar.AddLog(10);
            log.Add("line");
            yield return null;
            yield return null;

            foreach (var part in parts)
            {
                AssertInsideVertically(statusBar.Root, part.Root, part.GetType().Name);
            }
            Assert.LessOrEqual(log.Root.layout.height, statusBar.Root.layout.height, "Log が帯より高い");
            Assert.Greater(log.Root.Q("scroll").layout.width, 100f, "Log の表示領域の幅がつぶれている");
            AssertHasWidth(curve.Root.Q("canvas"), "Curve のプレビュー");
            AssertHasWidth(image.Root.Q("input"), "Image");
            AssertHasWidth(range.Root.Q(className: "unity-min-max-slider__tracker"), "RangeSlider のバー");
            AssertHasWidth(color.Root.Q("r"), "Color の欄");
            AssertHasWidth(transport.Root.Q("seek").Q(className: "unity-base-slider__tracker"), "Transport のシークバー");
            AssertHasWidth(vector.Root.Q(className: "unity-composite-field__field"), "Vector3 の欄");
        }

        [UnityTest]
        public IEnumerator StatusBarControlsShareVerticalPosition()
        {
            var names = new[] { "A", "B" };
            var button = UI.StatusBar.AddButton("Button");
            var row = UI.StatusBar.AddButtonRow(names);
            var select = UI.StatusBar.AddSelectButtons("Single", names);
            var multiSelect = UI.StatusBar.AddMultiSelectButtons("Multi", names);
            var toggle = UI.StatusBar.AddToggle("Toggle");
            var dropdown = UI.StatusBar.AddDropdown("Dropdown", names);
            var multiDropdown = UI.StatusBar.AddMultiDropdown("Multi Dropdown", names);
            var text = UI.StatusBar.AddTextField("Text", "Camera");
            var slider = UI.StatusBar.AddSlider("Slider", 0f, 10f, 5f);
            var transport = UI.StatusBar.AddTransport(10f, 30f);
            yield return null;
            yield return null;

            var expected = button.Root.Q<Button>().worldBound;
            Assert.AreEqual(14f, expected.height, 0.5f, "ボタンの高さ");
            var controls = new (string Name, VisualElement Element)[]
            {
                ("ButtonRow", row.Root.Q<Button>()),
                ("SelectButtons", select.Root.Q<Button>()),
                ("MultiSelectButtons", multiSelect.Root.Q<Button>()),
                ("Toggle", toggle.Root.Q(className: "unity-toggle__input")),
                ("Dropdown", dropdown.Root.Q(className: "unity-base-popup-field__input")),
                ("MultiDropdown", multiDropdown.Root.Q<Button>("header")),
                ("TextField", text.Root.Q(className: "unity-base-text-field__input")),
                ("Slider", slider.Root.Q(className: "unity-base-slider__input")),
                ("Transport のボタン", transport.Root.Q<Button>("play")),
                ("Transport の速度", transport.Root.Q(className: "unity-base-popup-field__input")),
            };
            foreach (var (name, element) in controls)
            {
                Assert.AreEqual(expected.y, element.worldBound.y, 0.5f, name + " の上の余白が違う");
                Assert.AreEqual(expected.height, element.worldBound.height, 0.5f, name + " の高さが違う");
            }
        }

        [UnityTest]
        public IEnumerator StatusBarSliderKnobsLeaveVerticalSpace()
        {
            var slider = UI.StatusBar.AddSlider("Slider", 0f, 10f, 5f);
            var transport = UI.StatusBar.AddTransport(10f, 30f);
            var range = UI.StatusBar.AddRangeSlider("Range", 0f, 10f, new Vector2(2f, 8f));
            yield return null;
            yield return null;

            var frame = slider.Root.Q(className: "unity-base-slider__input").worldBound;
            var knobs = new (string Name, VisualElement Element)[]
            {
                ("Slider", slider.Root.Q(className: "unity-base-slider__dragger")),
                ("Transport", transport.Root.Q("seek").Q(className: "unity-base-slider__dragger")),
                ("RangeSlider の下限", range.Root.Q(className: "unity-min-max-slider__min-thumb")),
                ("RangeSlider の上限", range.Root.Q(className: "unity-min-max-slider__max-thumb")),
            };
            foreach (var (name, knob) in knobs)
            {
                // 枠の 1px と、その内側の 2px を空ける
                Assert.AreEqual(frame.yMin + 3f, knob.worldBound.yMin, 0.5f, name + " のつまみの上の空きがない");
                Assert.AreEqual(frame.yMax - 3f, knob.worldBound.yMax, 0.5f, name + " のつまみの下の空きがない");
                Assert.AreEqual(5f, knob.worldBound.width, 0.5f, name + " のつまみの幅");
            }
        }

        [UnityTest]
        public IEnumerator StatusBarRangeSliderThumbsTouchBar()
        {
            var range = UI.StatusBar.AddRangeSlider("Range", 0f, 10f, new Vector2(2f, 8f));
            yield return null;
            yield return null;

            var bar = range.Root.Q(className: "unity-min-max-slider__dragger").worldBound;
            var minThumb = range.Root.Q(className: "unity-min-max-slider__min-thumb").worldBound;
            var maxThumb = range.Root.Q(className: "unity-min-max-slider__max-thumb").worldBound;
#if UNITY_2023_2_OR_NEWER
            Assert.AreEqual(bar.xMin, minThumb.xMax, 0.5f, "下限のつまみが帯から離れた");
            Assert.AreEqual(bar.xMax, maxThumb.xMin, 0.5f, "上限のつまみが帯から離れた");
#else
            // 2023.2 より前は、つまみが帯の内側の両端にある
            Assert.AreEqual(bar.xMin, minThumb.xMin, 0.5f, "下限のつまみが帯の端から離れた");
            Assert.AreEqual(bar.xMax, maxThumb.xMax, 0.5f, "上限のつまみが帯の端から離れた");
#endif
        }

        [UnityTest]
        public IEnumerator StatusBarToggleHasSameFrameGapAsWindow()
        {
            var toggle = UI.StatusBar.AddToggle("Toggle");
            yield return null;
            yield return null;

            var frame = toggle.Root.Q(className: "unity-toggle__input").worldBound;
            var checkmark = toggle.Root.Q(className: "unity-toggle__checkmark").worldBound;
            Assert.AreEqual(3f, checkmark.xMin - frame.xMin, 0.5f, "Toggle の枠と欄の間隔が、窓と違う");
        }

        [UnityTest]
        public IEnumerator TransportSeekBarHasSameSpaceOnBothSides()
        {
            var transport = UI.StatusBar.AddTransport(10f, 30f);
            yield return null;
            yield return null;

            var frame = transport.Root.Q("seek").Q(className: "unity-base-slider__input").worldBound;
            var tracker = transport.Root.Q("seek").Q(className: "unity-base-slider__tracker").worldBound;
            Assert.AreEqual(tracker.xMin - frame.xMin, frame.xMax - tracker.xMax, 0.5f, "シークバーの線の左右の余白が違う");
        }

        [UnityTest]
        public IEnumerator TransportSpeedKeepsGapFromLoopButton()
        {
            var transport = UI.StatusBar.AddTransport(10f, 30f);
            yield return null;
            yield return null;

            Assert.AreEqual(2f, transport.Root.Q("loop").worldBound.xMin - transport.Root.Q("speed").worldBound.xMax, 0.5f, "速度の欄とループのボタンの間隔");
        }

        [UnityTest]
        public IEnumerator StatusBarInputTextBoxIsNotShorterThanItsText()
        {
            var textField = UI.StatusBar.AddTextField("Text", "gyp");
            var dropdown = UI.StatusBar.AddDropdown("Dropdown", new[] { "gyp" });
            yield return null;
            yield return null;

            var texts = new (string Name, TextElement Element)[]
            {
                ("TextField", textField.Root.Q(className: "unity-base-text-field__input").Q<TextElement>()),
                ("Dropdown", dropdown.Root.Q<TextElement>(className: "unity-base-popup-field__text")),
            };
            foreach (var (name, text) in texts)
            {
                var textHeight = text.MeasureTextSize("gyp", 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).y;
                Assert.GreaterOrEqual(text.layout.height, textHeight, name + " の g や y の下が切れる");
            }
        }

        [UnityTest]
        public IEnumerator StatusBarLogLineIsNotShorterThanItsText()
        {
            var log = UI.StatusBar.AddLog(10);
            log.Add("gyp");
            yield return null;
            yield return null;

            var line = log.Root.Q<Label>(className: "uitkimgui-log__line");
            var textHeight = line.MeasureTextSize("gyp", 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).y;
            Assert.GreaterOrEqual(line.layout.height, textHeight, "g や y の下が切れる");
        }

        [UnityTest]
        public IEnumerator MultiDropdownListOpenedFromStatusBarFitsLongOption()
        {
            var part = UI.StatusBar.AddMultiDropdown("Multi", new[] { "Directional Light Shadows And Reflections" });
            var list = part.Root.Q(className: "uitkimgui-multidropdown__list");
            yield return null;
            yield return null;

            var header = part.Root.Q<Button>("header");
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = header;
                header.SendEvent(submit);
            }
            yield return null;
            yield return null;

            var optionLabel = list.Q<Toggle>().Q<Label>();
            Assert.Greater(list.layout.width, 100f, "一覧が、長い選択肢に合わせて広がらない");
            Assert.LessOrEqual(optionLabel.worldBound.xMax, list.worldBound.xMax + 0.5f, "選択肢の文字が、一覧からはみ出した");
        }

        [UnityTest]
        public IEnumerator SpaceInStatusBarBecomesHorizontalSpace()
        {
            var space = UI.StatusBar.AddSpace(40f);
            yield return null;
            yield return null;

            Assert.AreEqual(40f, space.Root.layout.width, 0.5f, "Space の値が、帯の横の余白になっていない");
        }

        [UnityTest]
        public IEnumerator WheelOnStatusBarLogKeepsLatestLine()
        {
            var log = UI.StatusBar.AddLog(10);
            yield return null;
            for (var i = 0; i < 5; i++)
            {
                log.Add("line " + i);
                yield return null;
            }
            yield return null;
            var scroll = log.Root.Q<ScrollView>("scroll");
            var latestOffset = scroll.scrollOffset.y;
            Assert.Greater(latestOffset, 0f, "行が 1 行に収まっていて、ホイールの検証にならない");
            Assert.AreEqual(Visibility.Hidden, scroll.verticalScroller.resolvedStyle.visibility, "隠れたスクロールバーを押せる");
            Assert.AreEqual(0f, scroll.verticalScroller.resolvedStyle.opacity, "隠れたスクロールバーのつまみが見える");

            var line = scroll.contentContainer[4];
            var systemEvent = new Event { type = EventType.ScrollWheel, mousePosition = line.worldBound.center, delta = new Vector2(0f, -3f) };
            using (var wheel = WheelEvent.GetPooled(systemEvent))
            {
                line.SendEvent(wheel);
            }
            yield return null;
            yield return null;

            Assert.AreEqual(latestOffset, scroll.scrollOffset.y, 0.5f, "ホイールで、最新の行から外れた");
        }

        [UnityTest]
        public IEnumerator CurveEditorOpenedFromStatusBarIsWideAndStyled()
        {
            var curve = UI.StatusBar.AddAnimationCurve("Curve", AnimationCurve.Linear(0f, 0f, 1f, 1f));
            var editor = curve.Root.Q("editor");
            yield return null;
            yield return null;

            Send(curve.Root.Q("canvas"), EventType.MouseDown, curve.Root.Q("canvas").worldBound.center, 0);
            yield return null;
            yield return null;

            Assert.GreaterOrEqual(editor.layout.width, 240f, "編集パネルが狭い");
            var fieldInput = editor.Q<FloatField>("time").Q(className: "unity-base-field__input");
            Assert.AreEqual(18f, fieldInput.layout.height, 0.5f, "編集パネルに、パーツの USS が届いていない");
        }

        // パーツのルートは max-height で抑えられるので、中の要素まで調べる。ScrollView の中身は切られるので、調べない
        private static void AssertInsideVertically(VisualElement bar, VisualElement element, string partName)
        {
            if (element.resolvedStyle.display == DisplayStyle.None)
            {
                return;
            }
            var name = partName + " の " + element.name + " (" + string.Join(" ", element.GetClasses()) + ") が帯からはみ出した";
            Assert.GreaterOrEqual(element.worldBound.yMin, bar.worldBound.yMin - 0.5f, name);
            Assert.LessOrEqual(element.worldBound.yMax, bar.worldBound.yMax + 0.5f, name);
            if (element is ScrollView)
            {
                return;
            }
            foreach (var child in element.hierarchy.Children())
            {
                AssertInsideVertically(bar, child, partName);
            }
        }

        private static void AssertHasWidth(VisualElement element, string name)
        {
            Assert.Greater(element.layout.width, 8f, name + " の幅がつぶれている");
        }

        [UnityTest]
        public IEnumerator LongPartLabelIsElidedInOneLine()
        {
            var window = UI.AddGenre("Label").AddWindow("Window");
            var shortToggle = window.AddToggle("Auto");
            var longToggle = window.AddToggle("とても長いとても長いとても長いラベルの文字列");
            yield return null;
            yield return null;

            var shortLabel = shortToggle.Root.Q<Label>("label");
            var longLabel = longToggle.Root.Q<Label>("label");
#if !UNITY_2023_2_OR_NEWER
            RepaintRuntimePanels();
#endif
            Assert.IsTrue(longLabel.isElided, "長いラベルが省略されない");
            Assert.IsFalse(shortLabel.isElided, "短いラベルまで省略された");
            Assert.AreEqual(shortToggle.Root.layout.height, longToggle.Root.layout.height, "長いラベルで行が高くなる");
        }

        [UnityTest]
        public IEnumerator RowButtonsHaveEqualWidthRegardlessOfNames()
        {
            var window = UI.AddGenre("Row").AddWindow("Window");
            var row = window.AddButtonRow(new[] { "A", "Medium name", "とても長いとても長いボタンの名前" });
            yield return null;
            yield return null;

            var buttons = row.Root.Query<Button>().ToList();
            Assert.AreEqual(buttons[0].layout.width, buttons[1].layout.width, 1f, "名前の長さで、ボタンの幅が変わる");
            Assert.AreEqual(buttons[0].layout.width, buttons[2].layout.width, 1f, "長い名前のボタンが広がる");
            Assert.AreEqual(buttons[0].layout.y, buttons[2].layout.y, "ボタンが折り返した");
        }

        [UnityTest]
        public IEnumerator MouseWheelScrollSizeAppliesToExistingAndNewScrollViews()
        {
            var window = UI.AddGenre("Wheel").AddWindow("Existing");
            var log = window.AddLog(10);
            UI.MouseWheelScrollSize.Value = 90f;
            var newWindow = UI.AddGenre("Wheel").AddWindow("New");
            yield return null;

            var genreColumn = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q<ScrollView>("genres");
            Assert.AreEqual(90f, window.Root.Q<ScrollView>("content").mouseWheelScrollSize, "既存の窓に反映されない");
            Assert.AreEqual(90f, newWindow.Root.Q<ScrollView>("content").mouseWheelScrollSize, "あとから作った窓に反映されない");
            Assert.AreEqual(90f, log.Root.Q<ScrollView>("scroll").mouseWheelScrollSize, "Log に反映されない");
            Assert.AreEqual(90f, genreColumn.mouseWheelScrollSize, "ジャンルの列に反映されない");
        }

        [UnityTest]
        public IEnumerator RecordButtonFillsWindowAndIsSquareInStatusBar()
        {
            var windowPart = UI.AddGenre("Record").AddWindow("Window").AddRecordButton();
            var barPart = UI.StatusBar.AddRecordButton();
            barPart.IsRecording.Value = true;
            yield return null;
            yield return null;

            var windowButton = windowPart.Root.Q<Button>("button");
            Assert.AreEqual(38f, windowButton.layout.height, 0.5f, "窓のボタンが 2 行分の高さでない");
            Assert.AreEqual(windowPart.Root.layout.width - 4f, windowButton.layout.width, 0.5f, "窓のボタンが幅いっぱいでない");
            var barButton = barPart.Root.Q<Button>("button");
            Assert.Greater(barButton.layout.height, 8f, "上部バーのボタンがつぶれている");
            Assert.AreEqual(barButton.layout.height, barButton.layout.width, 0.5f, "上部バーのボタンが正方形でない");
            var recordColor = windowPart.Root.Q<ShapeIcon>().resolvedStyle.color;
            var stopColor = barPart.Root.Q<ShapeIcon>().resolvedStyle.color;
            Assert.Greater(recordColor.r, recordColor.g * 2f, "停止中の丸が赤くない");
            Assert.Less(stopColor.r, stopColor.g * 2f, "録画中の四角が赤い");
        }

        [UnityTest]
        public IEnumerator RecordButtonKeepsSizeInOverflowingStatusBar()
        {
            var part = UI.StatusBar.AddRecordButton();
            for (var index = 0; index < 40; index++)
            {
                UI.StatusBar.AddLabel(new string('W', 40));
            }
            yield return null;
            yield return null;

            var button = part.Root.Q<Button>("button");
            Assert.AreEqual(button.layout.height, button.layout.width, 0.5f, "帯があふれると、ボタンが正方形でない");
            Assert.GreaterOrEqual(part.Root.layout.width, button.layout.width - 0.5f, "帯があふれると、ボタンがパーツからはみ出す");
        }

        [UnityTest]
        public IEnumerator RecordButtonClickDoesNotChangeIsRecording()
        {
            var window = UI.AddGenre("Record").AddWindow("Window");
            var part = window.AddRecordButton();
            var clickCount = 0;
            part.Clicked += () => clickCount++;
            yield return null;

            var button = part.Root.Q<Button>("button");
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }

            Assert.AreEqual(1, clickCount, "押下が通知されない");
            Assert.IsFalse(part.IsRecording.Value, "押しただけで録画中になった");
        }

#if !UNITY_2023_2_OR_NEWER
        // 2022.3 の batch mode は実行時のパネルを描画せず、isElided は描画のときに決まるので、描画させる
        private static void RepaintRuntimePanels()
        {
            var utility = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
            foreach (var name in new[] { "UpdateRuntimePanels", "RepaintOverlayPanels" })
            {
                utility.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).Invoke(null, null);
            }
        }
#endif

        private TDevice AddDevice<TDevice>() where TDevice : InputDevice
        {
            var device = InputSystem.AddDevice<TDevice>();
            addedDevices.Add(device);
            return device;
        }

        // UI Toolkit のポインタイベントを、欄へ直接送る。押し、1 フレーム待ってから、横へ動かし、離す
        private static IEnumerator Drag(VisualElement field, float pixels, int button)
        {
            var start = field.worldBound.center;
            Send(field, EventType.MouseDown, start, button);
            yield return null;
            yield return null;
            Send(field, EventType.MouseMove, start + new Vector2(pixels, 0f), button);
            Send(field, EventType.MouseUp, start + new Vector2(pixels, 0f), button);
            yield return null;
        }

        private static void Send(VisualElement field, EventType type, Vector2 position, int button)
        {
            var systemEvent = new Event { type = type, mousePosition = position, button = button };
            switch (type)
            {
                case EventType.MouseDown:
                    using (var down = PointerDownEvent.GetPooled(systemEvent))
                    {
                        field.SendEvent(down);
                    }
                    break;
                case EventType.MouseUp:
                    using (var up = PointerUpEvent.GetPooled(systemEvent))
                    {
                        field.SendEvent(up);
                    }
                    break;
                default:
                    using (var move = PointerMoveEvent.GetPooled(systemEvent))
                    {
                        field.SendEvent(move);
                    }
                    break;
            }
        }

        private static IEnumerator PressAndRelease(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator RangeSliderPartsAreVerticallyCentered()
        {
            var window = UI.AddGenre("Range").AddWindow("Thumb");
            var range = window.AddRangeSlider("Range", 0f, 10f, new Vector2(2f, 8f));
            yield return null;
            yield return null;

            var inputCenterY = range.Root.Q(className: "unity-min-max-slider__input").worldBound.center.y;
            var trackerCenterY = range.Root.Q(className: "unity-min-max-slider__tracker").worldBound.center.y;
            var draggerCenterY = range.Root.Q(className: "unity-min-max-slider__dragger").worldBound.center.y;
            var minThumbCenterY = range.Root.Q(className: "unity-min-max-slider__min-thumb").worldBound.center.y;
            var maxThumbCenterY = range.Root.Q(className: "unity-min-max-slider__max-thumb").worldBound.center.y;

            Assert.AreEqual(inputCenterY, trackerCenterY, 0.5f, "線が、入力部の中央にない");
            Assert.AreEqual(trackerCenterY, draggerCenterY, 0.5f, "帯が、線の中央にない");
            Assert.AreEqual(trackerCenterY, minThumbCenterY, 0.5f, "下限のつまみが、線の中央にない");
            Assert.AreEqual(trackerCenterY, maxThumbCenterY, 0.5f, "上限のつまみが、線の中央にない");
        }

        [UnityTest]
        public IEnumerator IntRangeSliderControlsUpdateValue()
        {
            var window = UI.AddGenre("Range").AddWindow("Window");
            var range = window.AddIntRangeSlider("Range", 0, 10, new Vector2Int(2, 8));
            yield return null;
            yield return null;

            range.Root.Q<IntegerField>("upper").value = 99;
            Assert.AreEqual(new Vector2Int(2, 10), range.Value.Value, "integer field input");

            range.Root.Q<MinMaxSlider>("input").value = new Vector2(3.4f, 8f);
            Assert.AreEqual(new Vector2Int(3, 8), range.Value.Value, "slider input");
        }
    }
}
