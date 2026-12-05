using UnityEditor;

namespace UitkImgui.Editor
{
    internal static class UitkImguiSettingsProvider
    {
        [SettingsProvider]
        private static SettingsProvider Create()
        {
            return new SettingsProvider("Project/UitkImgui", SettingsScope.Project) { guiHandler = _ => Draw() };
        }

        private static void Draw()
        {
#if !UNITY_2023_2_OR_NEWER
            // define を変えると再コンパイルが走るので、Play 中は変えさせない
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                var isCreating = AutoEventSystemDefine.IsCreatingEventSystem;
                if (EditorGUILayout.ToggleLeft("Create EventSystem", isCreating) != isCreating)
                {
                    AutoEventSystemDefine.SetCreatingEventSystem(!isCreating);
                }
            }
#endif
            var settings = UitkImguiProjectSettings.instance;
            var isAutoAssigning = EditorGUILayout.ToggleLeft("Auto Assign Input Actions", settings.IsAutoAssigningInputActions);
            if (isAutoAssigning == settings.IsAutoAssigningInputActions)
            {
                return;
            }
            settings.IsAutoAssigningInputActions = isAutoAssigning;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                InputActionInstaller.InstallAfterPlayMode();
                return;
            }
            InputActionInstaller.InstallIfEnabled();
        }
    }
}
