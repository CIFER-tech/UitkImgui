using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;

namespace UitkImgui.Editor
{
    // ビルドしたプレイヤでも効くように、設定は Scripting Define Symbols に持つ
    internal static class AutoEventSystemDefine
    {
        internal const string Symbol = "UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM";

        internal static bool IsCreatingEventSystem => !PlayerSettings.GetScriptingDefineSymbols(ActiveTarget).Split(';').Contains(Symbol);

        // Editor のスクリプトは、Build Settings で選んでいるものではなく、アクティブなターゲットの define でコンパイルされる
        private static NamedBuildTarget ActiveTarget
        {
            get
            {
                var group = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
                var isDedicatedServer = group == BuildTargetGroup.Standalone
                    && EditorUserBuildSettings.standaloneBuildSubtarget == StandaloneBuildSubtarget.Server;
                return isDedicatedServer ? NamedBuildTarget.Server : NamedBuildTarget.FromBuildTargetGroup(group);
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
                WriteSymbol(NamedBuildTarget.FromBuildTargetGroup(group), !isCreating);
            }
            // Dedicated Server の define は、BuildTargetGroup からは得られない
            WriteSymbol(NamedBuildTarget.Server, !isCreating);
        }

        private static void WriteSymbol(NamedBuildTarget target, bool hasSymbol)
        {
            var defines = PlayerSettings.GetScriptingDefineSymbols(target);
            var editedDefines = WithSymbol(defines, hasSymbol);
            if (editedDefines != defines)
            {
                PlayerSettings.SetScriptingDefineSymbols(target, editedDefines);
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
