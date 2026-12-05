using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;

namespace UitkImgui.Editor
{
    // ビルドしたプレイヤーでも効くように、設定は Scripting Define Symbols に持つ
    internal static class AutoEventSystemDefine
    {
        internal const string Symbol = "UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM";

        internal static bool IsCreatingEventSystem
        {
            get
            {
                var target = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
                return !PlayerSettings.GetScriptingDefineSymbols(target).Split(';').Contains(Symbol);
            }
        }

        // ビルドターゲットを切り替えても同じ動作になるよう、すべてのグループに書く
        internal static void SetCreatingEventSystem(bool isCreating)
        {
            foreach (var field in typeof(BuildTargetGroup).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var group = (BuildTargetGroup)field.GetValue(null);
                if (group == BuildTargetGroup.Unknown || field.IsDefined(typeof(ObsoleteAttribute), false))
                {
                    continue;
                }
                var target = NamedBuildTarget.FromBuildTargetGroup(group);
                var defines = PlayerSettings.GetScriptingDefineSymbols(target);
                var editedDefines = WithSymbol(defines, !isCreating);
                if (editedDefines != defines)
                {
                    PlayerSettings.SetScriptingDefineSymbols(target, editedDefines);
                }
            }
        }

        internal static string WithSymbol(string defines, bool hasSymbol)
        {
            var symbols = defines.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Where(symbol => symbol != Symbol);
            if (hasSymbol)
            {
                symbols = symbols.Append(Symbol);
            }
            return string.Join(";", symbols);
        }
    }
}
