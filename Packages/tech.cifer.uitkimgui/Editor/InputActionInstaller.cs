using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UitkImgui.Editor
{
    [InitializeOnLoad]
    internal static class InputActionInstaller
    {
        // Project Settings の Input System Package が、新しく作るときの場所
        private const string NewAssetPath = "Assets/InputSystem_Actions.inputactions";

        static InputActionInstaller()
        {
            // 読み込みの途中は、AssetDatabase と project-wide actions の準備ができていない
            EditorApplication.delayCall += InstallIfEnabled;
        }

        // 毎回やり直すと、書き換えられないプロジェクトで、Play を終えるたびに警告が出るので、必要なときだけ予約する
        internal static void InstallAfterPlayMode()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                // Input System が、実行中に変わったアセットを読み直したあとに足す
                EditorApplication.delayCall += InstallIfEnabled;
            }
        }

        internal static void InstallIfEnabled()
        {
            // project-wide actions は、Play 中には差し替えられない
            if (!UitkImguiProjectSettings.instance.IsAutoAssigningInputActions || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            var projectActions = InputSystem.actions;
            var assetPath = projectActions != null ? AssetDatabase.GetAssetPath(projectActions) : ChooseUnassignedAssetPath();
            var editedActions = ScriptableObject.CreateInstance<InputActionAsset>();
            editedActions.name = Path.GetFileNameWithoutExtension(assetPath);
            if (projectActions != null)
            {
                editedActions.LoadFromJson(projectActions.ToJson());
            }
            else if (File.Exists(assetPath))
            {
                editedActions.LoadFromJson(File.ReadAllText(assetPath));
            }

            if (AddMissingActions(editedActions))
            {
                // Packages/ の下などは、書き換えられない。バージョン管理がチェックアウトするまで、読み取り専用のこともある
                var isWritableAsset = assetPath.StartsWith("Assets/", StringComparison.Ordinal)
                    && assetPath.EndsWith("." + InputActionAsset.Extension, StringComparison.Ordinal)
                    && !(File.Exists(assetPath) && new FileInfo(assetPath).IsReadOnly);
                if (isWritableAsset)
                {
                    File.WriteAllText(assetPath, editedActions.ToJson());
                    AssetDatabase.ImportAsset(assetPath);
                }
                else
                {
                    Debug.LogWarning("UitkImgui: project-wide actions (" + assetPath + ") は書き換えられないので、UitkImgui のアクションを足せません。");
                }
            }
            UnityEngine.Object.DestroyImmediate(editedActions);

            if (projectActions == null)
            {
                InputSystem.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(assetPath);
            }
        }

        // 利用側が別の用途で持つアセットを project-wide にすると、その map まで起動時に有効になるので、
        // 同じ名前のファイルは、UitkImgui の map があるときだけ使う
        private static string ChooseUnassignedAssetPath()
        {
            if (!File.Exists(NewAssetPath) || HasUitkImguiMap(File.ReadAllText(NewAssetPath)))
            {
                return NewAssetPath;
            }
            return AssetDatabase.GenerateUniqueAssetPath(NewAssetPath);
        }

        internal static bool HasUitkImguiMap(string actionsJson)
        {
            var actions = ScriptableObject.CreateInstance<InputActionAsset>();
            actions.LoadFromJson(actionsJson);
            var hasMap = actions.FindActionMap(InputActionNames.ActionMap) != null;
            UnityEngine.Object.DestroyImmediate(actions);
            return hasMap;
        }

        // 利用側が変えた割り当てを戻さないよう、ないアクションと、割り当てが 1 つもないアクションにだけ足す
        internal static bool AddMissingActions(InputActionAsset actions)
        {
            var actionMap = actions.FindActionMap(InputActionNames.ActionMap) ?? actions.AddActionMap(InputActionNames.ActionMap);
            var isToggleAdded = AddMissingAction(actionMap, InputActionNames.ToggleVisibility, InputActionType.Button, "<Keyboard>/tab");
            var isZoomAdded = AddMissingAction(actionMap, InputActionNames.CurveZoom, InputActionType.Value, "<Mouse>/scroll");
            var isPanAdded = AddMissingAction(actionMap, InputActionNames.CurvePan, InputActionType.Button, "<Mouse>/middleButton");
            return isToggleAdded || isZoomAdded || isPanAdded;
        }

        private static bool AddMissingAction(InputActionMap actionMap, string actionName, InputActionType type, string defaultBindingPath)
        {
            var action = actionMap.FindAction(actionName) ?? actionMap.AddAction(actionName, type);
            if (action.bindings.Count > 0)
            {
                return false;
            }
            action.AddBinding(defaultBindingPath);
            return true;
        }
    }
}
