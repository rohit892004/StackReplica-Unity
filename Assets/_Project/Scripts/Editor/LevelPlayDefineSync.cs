using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;

namespace StackReplica.Editor
{
    /// <summary>
    /// Automatically toggles the LEVELPLAY_SDK scripting define when the
    /// Ads Mediation (com.unity.services.levelplay) package is installed or removed.
    /// </summary>
    [InitializeOnLoad]
    public static class LevelPlayDefineSync
    {
        const string Define = "LEVELPLAY_SDK";
        const string AssemblyName = "Unity.LevelPlay";

        static LevelPlayDefineSync()
        {
            bool hasSdk = HasAssembly(AssemblyName);
            SyncTarget(NamedBuildTarget.Android, hasSdk);
            SyncTarget(NamedBuildTarget.Standalone, hasSdk);
        }

        static bool HasAssembly(string name)
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                if (assemblies[i].GetName().Name == name) return true;
            }
            return false;
        }

        static void SyncTarget(NamedBuildTarget target, bool shouldExist)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] defines);
            var list = new List<string>(defines);
            bool exists = list.Contains(Define);

            if (shouldExist == exists) return;

            if (shouldExist) list.Add(Define);
            else list.Remove(Define);

            PlayerSettings.SetScriptingDefineSymbols(target, list.ToArray());
        }
    }
}
