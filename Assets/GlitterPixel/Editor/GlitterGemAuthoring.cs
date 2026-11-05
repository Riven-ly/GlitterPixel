using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterGemAuthoring
    {
        const string Folder="Assets/GlitterPixel/Materials/";
        [MenuItem("Glitter Pixel/Apply 08 Gem materials")]
        public static void Apply()
        {
            Directory.CreateDirectory(Folder);
            var palette=Composite("GemPaletteComposite",false);var flight=Composite("GemFlightComposite",true);
            var gem=Board("Gem");var yarn=Board("Yarn");var shimmer=Board("Shimmer");
            string itemPath="Assets/GlitterPixel/Prefabs/PaletteItem.prefab";
            var item=PrefabUtility.LoadPrefabContents(itemPath);SetItem(item.GetComponent<GlitterPaletteItem>(),palette);PrefabUtility.SaveAsPrefabAsset(item,itemPath);PrefabUtility.UnloadPrefabContents(item);
            string uiPath="Assets/GlitterPixel/Prefabs/GlitterPixelUI.prefab";
            var ui=PrefabUtility.LoadPrefabContents(uiPath);SetUI(ui.GetComponent<GlitterApp>(),palette,flight,gem,yarn,shimmer);PrefabUtility.SaveAsPrefabAsset(ui,uiPath);PrefabUtility.UnloadPrefabContents(ui);
            SetUI(Object.FindObjectOfType<GlitterApp>(),palette,flight,gem,yarn,shimmer);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[GlitterPixel 08] Original Gem composites and static board shader dependencies saved.");
        }
        static Material LoadOrCreate(string name,Shader shader)
        {
            string path=Folder+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}
            material.shader=shader;return material;
        }
        static Material Composite(string name,bool vertex)
        {
            var m=LoadOrCreate(name,Shader.Find("GlitterPixel/GemComposite"));m.SetFloat("_UseVertexColor",vertex?1:0);
            m.SetTexture("base_tex",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GlitterPixel/Resources/Original/assets/ui/gameplay/img_baoshi_di.png"));
            m.SetTexture("highlight_tex",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GlitterPixel/Resources/Original/assets/ui/gameplay/img_baoshi.png"));EditorUtility.SetDirty(m);return m;
        }
        static Material Board(string skin)=>LoadOrCreate(skin+"Board",Shader.Find("GlitterPixel/"+skin));
        public static Material PaletteTemplate()=>Composite("GemPaletteComposite",false);
        public static void BindDefaults(GlitterApp app)
        {Directory.CreateDirectory(Folder);SetUI(app,PaletteTemplate(),Composite("GemFlightComposite",true),Board("Gem"),Board("Yarn"),Board("Shimmer"));}
        static void SetItem(GlitterPaletteItem item,Material material)
        {item.gemCompositeTemplate=material;item.gemBase.material=material;item.gemBase.color=Color.white;item.gemHighlight.gameObject.SetActive(false);EditorUtility.SetDirty(item);}
        static void SetUI(GlitterApp app,Material palette,Material flight,Material gem,Material yarn,Material shimmer)
        {
            if(app.completionSource==null){app.completionSource=app.gameObject.AddComponent<AudioSource>();app.completionSource.playOnAwake=false;}
            app.campaignGroup=1;app.board.gemBoardTemplate=gem;app.board.yarnBoardTemplate=yarn;app.board.shimmerBoardTemplate=shimmer;
            foreach(var item in app.paletteItems)SetItem(item,palette);
            foreach(var graphic in app.GetComponentsInChildren<GlitterFlightGraphic>(true))graphic.gemCompositeMaterial=flight;
            EditorUtility.SetDirty(app);EditorUtility.SetDirty(app.board);
        }
    }
}
