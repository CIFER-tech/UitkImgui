using UnityEditor;
using UnityEngine;

namespace UitkImgui.Editor
{
    // 自動割り当てを止めた状態を、チームで共有できるよう、ProjectSettings/ に保存する
    [FilePath("ProjectSettings/UitkImguiSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class UitkImguiProjectSettings : ScriptableSingleton<UitkImguiProjectSettings>
    {
        [SerializeField] private bool isAutoAssigningInputActions = true;

        internal bool IsAutoAssigningInputActions
        {
            get => isAutoAssigningInputActions;
            set
            {
                isAutoAssigningInputActions = value;
                Save(true);
            }
        }
    }
}
