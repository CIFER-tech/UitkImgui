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
