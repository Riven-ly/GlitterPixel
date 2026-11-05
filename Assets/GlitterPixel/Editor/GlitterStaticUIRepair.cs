using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static class GlitterStaticUIRepair
    {
        [MenuItem("Glitter Pixel/Verification/04 Repair missing UI renderers")]
        public static void Repair()
        {
            int count=0;
            foreach(var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())count+=RepairRoot(go);
            foreach(string path in new[]{"Assets/GlitterPixel/Prefabs/PaletteItem.prefab","Assets/GlitterPixel/Prefabs/GlitterPixelUI.prefab"})
            {
                var root=PrefabUtility.LoadPrefabContents(path);
                try{count+=RepairRoot(root);PrefabUtility.SaveAsPrefabAsset(root,path);}
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            File.WriteAllText("work/glitter-pixel/verification/static-ui-renderers.json","{\"repaired\":"+count+",\"result\":\"saved scene and prefabs; runtime check pending\"}");
            Debug.Log("[GlitterPixel 04] Missing UI renderer repair saved. Count: "+count);
        }
        static int RepairRoot(GameObject root)
        {
            int count=0;foreach(var graphic in root.GetComponentsInChildren<Graphic>(true))
                if(graphic.GetComponent<CanvasRenderer>()==null){graphic.gameObject.AddComponent<CanvasRenderer>();count++;}
            return count;
        }
        [MenuItem("Glitter Pixel/Verification/04 Repair original font clipping")]
        public static void RepairFont()
        {
            Selection.activeObject=null;
            foreach(var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())FixText(go);
            foreach(string path in new[]{"Assets/GlitterPixel/Prefabs/PaletteItem.prefab","Assets/GlitterPixel/Prefabs/GlitterPixelUI.prefab"})
            {
                var root=PrefabUtility.LoadPrefabContents(path);
                try{FixText(root);PrefabUtility.SaveAsPrefabAsset(root,path);}
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[GlitterPixel 04] Original font clipping repaired in static scene and prefabs.");
        }
        static void FixText(GameObject root)
        {
            foreach(var text in root.GetComponentsInChildren<Text>(true)){text.verticalOverflow=VerticalWrapMode.Overflow;text.alignByGeometry=true;}
        }
        [MenuItem("Glitter Pixel/Verification/04 Snapshot runtime bindings")]
        public static void Snapshot()
        {
            var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();if(app==null)throw new InvalidOperationException("No GlitterApp");
            int missingRenderer=0;foreach(var graphic in app.GetComponentsInChildren<Graphic>(true))if(graphic.GetComponent<CanvasRenderer>()==null)missingRenderer++;
            var snapshot=new RuntimeSnapshot{missingRenderers=missingRenderer,coinText=app.coinLabels[0].text,progressText=app.progressLabel.text,
                playerReady=app.Player!=null,boardReady=app.State!=null,playing=EditorApplication.isPlaying,gameView=new Vector2(Screen.width,Screen.height)};
            File.WriteAllText("work/glitter-pixel/verification/static-ui-runtime.json",JsonUtility.ToJson(snapshot,true));
            Debug.Log("[GlitterPixel 04] Runtime binding snapshot saved.");
        }
        [Serializable] class RuntimeSnapshot{public int missingRenderers;public string coinText,progressText;public bool playerReady,boardReady,playing;public Vector2 gameView;}
        [MenuItem("Glitter Pixel/Verification/04 Portrait game view")]
        public static void Portrait()
        {
            var assembly=typeof(UnityEditor.Editor).Assembly;
            var sizesType=assembly.GetType("UnityEditor.GameViewSizes");var groupType=assembly.GetType("UnityEditor.GameViewSizeGroupType");
            var sizes=sizesType.GetProperty("instance",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
            var group=sizesType.GetMethod("GetGroup").Invoke(sizes,new[]{Enum.Parse(groupType,"Standalone")});
            var gt=group.GetType();int count=(int)gt.GetMethod("GetTotalCount").Invoke(group,null),selected=-1;
            for(int i=0;i<count;i++)
            {
                var size=gt.GetMethod("GetGameViewSize").Invoke(group,new object[]{i});var st=size.GetType();
                if((int)st.GetProperty("width").GetValue(size)==720&&(int)st.GetProperty("height").GetValue(size)==1280){selected=i;break;}
            }
            if(selected<0)
            {
                var sizeType=assembly.GetType("UnityEditor.GameViewSize");var enumType=assembly.GetType("UnityEditor.GameViewSizeType");
                var size=Activator.CreateInstance(sizeType,new object[]{Enum.Parse(enumType,"FixedResolution"),720,1280,"Glitter Pixel 720x1280"});
                gt.GetMethod("AddCustomSize").Invoke(group,new[]{size});selected=count;
            }
            var viewType=assembly.GetType("UnityEditor.GameView");var view=EditorWindow.GetWindow(viewType);
            viewType.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(view,selected);
            view.Repaint();Debug.Log("[GlitterPixel 04] Portrait Game View selected.");
        }
    }
}
