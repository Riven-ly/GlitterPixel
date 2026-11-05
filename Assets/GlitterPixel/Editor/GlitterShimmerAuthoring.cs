using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static class GlitterShimmerAuthoring
    {
        const string Base="Assets/GlitterPixel/";
        [MenuItem("Glitter Pixel/Apply 10 Shimmer presentation")]
        public static void Apply()
        {
            string itemPath=Base+"Prefabs/PaletteItem.prefab";
            var item=PrefabUtility.LoadPrefabContents(itemPath);SetItem(item.GetComponent<GlitterPaletteItem>(),PaletteTemplate(),SelectionTemplate());PrefabUtility.SaveAsPrefabAsset(item,itemPath);PrefabUtility.UnloadPrefabContents(item);
            string uiPath=Base+"Prefabs/GlitterPixelUI.prefab";
            var ui=PrefabUtility.LoadPrefabContents(uiPath);BindDefaults(ui.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(ui,uiPath);PrefabUtility.UnloadPrefabContents(ui);
            BindDefaults(Object.FindObjectOfType<GlitterApp>());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[GlitterPixel 10] Original Shimmer palette, 64 liquid slots and 64 landing slots saved.");
        }
        static Material Material(string name,string shader,bool ring=false)
        {
            Directory.CreateDirectory(Base+"Materials");string path=Base+"Materials/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("GlitterPixel/"+shader));AssetDatabase.CreateAsset(m,path);}
            m.shader=Shader.Find("GlitterPixel/"+shader);
            m.SetTexture("liquid_base_tex",AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Resources/Original/assets/skins/shimmer/palette/shimmer_color_base.png"));
            m.SetTexture("liquid_detail_tex",AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Resources/Original/assets/skins/shimmer/palette/shimmer_color_detail.png"));
            if(shader=="ShimmerPalette"){m.SetFloat("selection_ring",ring?1:0);m.SetColor("palette_color",ring?new Color32(149,129,181,255):Color.white);}
            EditorUtility.SetDirty(m);return m;
        }
        public static Material PaletteTemplate()=>Material("ShimmerPalette","ShimmerPalette");
        public static Material SelectionTemplate()=>Material("ShimmerSelection","ShimmerPalette",true);
        static RectTransform Rect(Transform parent,string name,bool full)
        {
            var existing=parent.Find(name);if(existing!=null)return (RectTransform)existing;
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            if(full){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
            else {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);}
            return r;
        }
        public static void SetItem(GlitterPaletteItem item,Material palette,Material selection)
        {
            var ring=Rect(item.shimmer.transform,"LiquidSelectionContour",false);ring.sizeDelta=Vector2.one*125.4f;ring.anchoredPosition=new Vector2(-7.7f,7.7f);ring.SetAsFirstSibling();
            var image=ring.GetComponent<Image>();if(image==null)image=ring.gameObject.AddComponent<Image>();image.material=selection;image.color=new Color(1,1,1,0);image.raycastTarget=false;
            item.shimmerSelection=image;item.shimmerPaletteTemplate=palette;item.shimmerBase.material=palette;item.shimmerBase.color=Color.white;item.shimmerDetail.gameObject.SetActive(false);
            EditorUtility.SetDirty(item);
        }
        public static void BindDefaults(GlitterApp app)
        {
            var palette=PaletteTemplate();var selection=SelectionTemplate();foreach(var item in app.paletteItems)SetItem(item,palette,selection);
            var fill=app.GetComponent<GlitterShimmerFill>();if(fill==null)fill=app.gameObject.AddComponent<GlitterShimmerFill>();fill.app=app;app.shimmerFill=fill;
            fill.liquidTemplate=Material("ShimmerLiquid","ShimmerLiquid");fill.liquidSlots=new Image[64];fill.landingSlots=new GlitterShimmerLandingSlot[64];
            var layer=Rect(app.transform.Find("FillFlights"),"Shimmer",true);var liquidLayer=Rect(layer,"Liquids",true);var landingLayer=Rect(layer,"LandingParticles",true);
            var catalog=JsonUtility.FromJson<GlitterParticleCatalog>(File.ReadAllText(Base+"Resources/Effects/OriginalParticles.json"));var effect=catalog.effects.Single(e=>e.id=="effect_pifu_yanliao");
            for(int i=0;i<64;i++)
            {
                var r=Rect(liquidLayer,"Liquid_"+i.ToString("00"),false);r.pivot=new Vector2(.5f,.5f);r.sizeDelta=Vector2.one*110;
                var image=r.GetComponent<Image>();if(image==null)image=r.gameObject.AddComponent<Image>();image.color=Color.white;image.material=fill.liquidTemplate;image.raycastTarget=false;image.gameObject.SetActive(false);fill.liquidSlots[i]=image;
                var slot=Rect(landingLayer,"Landing_"+i.ToString("00"),true);var emitters=new GlitterParticleGraphic[effect.emitters.Length];
                for(int p=0;p<emitters.Length;p++)
                {
                    var node=Rect(slot,effect.emitters[p].name,true);var g=node.GetComponent<GlitterParticleGraphic>();if(g==null)g=node.gameObject.AddComponent<GlitterParticleGraphic>();
                    g.app=app;g.preset=effect.emitters[p];g.particleTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Resources/Original/"+g.preset.texture+".png");g.raycastTarget=false;emitters[p]=g;EditorUtility.SetDirty(g);
                }
                fill.landingSlots[i]=new GlitterShimmerLandingSlot{emitters=emitters};
            }
            EditorUtility.SetDirty(fill);EditorUtility.SetDirty(app);
        }
        [MenuItem("Glitter Pixel/Observe 10 Shimmer filling")]
        public static void Observe()
        {
            var app=Object.FindObjectOfType<GlitterApp>();int seed=app.State.Board.Pixels[app.Selected].First(app.State.CanFill);
            app.gameObject.AddComponent<GlitterFillObservation>().BeginPalette(app,seed,"10");
        }
    }
}
