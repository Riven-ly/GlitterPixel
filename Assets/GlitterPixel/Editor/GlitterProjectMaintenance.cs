using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterProjectMaintenance
    {
        [MenuItem("Glitter Pixel/Project/Configure 2D Built-in editing")]
        public static void Configure2DEditing()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before changing the default editing mode.");
            EditorSettings.defaultBehaviorMode=EditorBehaviorMode.Mode2D;
            EditorSettings.spritePackerMode=SpritePackerMode.SpriteAtlasV2;
            var view=SceneView.lastActiveSceneView;if(view!=null){view.in2DMode=true;view.Repaint();}
            AssetDatabase.SaveAssets();
            if(EditorSettings.defaultBehaviorMode!=EditorBehaviorMode.Mode2D||EditorSettings.spritePackerMode!=SpritePackerMode.SpriteAtlasV2)
                throw new InvalidOperationException("2D editor settings were not applied.");
            Debug.Log("[GlitterPixel] 2D editing configured: Mode2D and Sprite Atlas V2.");
        }

        [MenuItem("Glitter Pixel/Project/Configure Android architectures")]
        public static void ConfigureAndroid()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARMv7|AndroidArchitecture.ARM64;
            AssetDatabase.SaveAssets();
            if(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)!=ScriptingImplementation.IL2CPP||
               PlayerSettings.Android.targetArchitectures!=(AndroidArchitecture.ARMv7|AndroidArchitecture.ARM64))
                throw new InvalidOperationException("Android build settings were not applied.");
            Debug.Log("[GlitterPixel] Android configured: IL2CPP, ARMv7 + ARM64.");
        }

        [MenuItem("Glitter Pixel/Project/Unlink unused Unity Cloud project")]
        public static void UnlinkUnusedCloudProject()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before changing the local cloud association.");
            if(string.IsNullOrEmpty(CloudProjectSettings.projectId))
            {Debug.Log("[GlitterPixel] No Unity Cloud project is linked.");return;}
            // This is the same local unlink operation used by the Unity 2022.3 Services settings.
            // UnityConnect is internal, so resolve the version's editor binding without taking a compile dependency.
            var type=AppDomain.CurrentDomain.GetAssemblies().Select(assembly=>assembly.GetType("UnityEditor.Connect.UnityConnect")).FirstOrDefault(candidate=>candidate!=null);
            var instance=type?.GetProperty("instance",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(null);
            var unlink=type?.GetMethod("UnbindProject",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic, null,Type.EmptyTypes,null);
            if(instance==null||unlink==null)throw new NotSupportedException("This Editor does not expose the Unity Cloud unlink operation.");
            unlink.Invoke(instance,null);
            AssetDatabase.SaveAssets();
            if(!string.IsNullOrEmpty(CloudProjectSettings.projectId))throw new InvalidOperationException("The local Unity Cloud association is still present.");
            Debug.Log("[GlitterPixel] Unused local Unity Cloud association removed. Cloud project data was not changed.");
        }
    }
}
