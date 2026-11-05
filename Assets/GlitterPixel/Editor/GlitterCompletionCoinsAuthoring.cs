using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterFeedbackAuthoring
    {
        [MenuItem("Glitter Pixel/Apply 19 completion coins")]
        public static void ApplyCompletionCoins()
        {
            var prefab=PrefabUtility.LoadPrefabContents(Base+"Prefabs/GlitterPixelUI.prefab");BindCompletionCoins(prefab.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(prefab,Base+"Prefabs/GlitterPixelUI.prefab");PrefabUtility.UnloadPrefabContents(prefab);
            BindCompletionCoins(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("[GlitterPixel 19.6] Static coin flight, ten arrival emitters and held balance saved.");
        }
        static Texture2D CompletionCoinTexture(string source,string name)
        {
            string folder=Base+"Textures";if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder(Base.TrimEnd('/'),"Textures");string path=folder+"/"+name+".png";if(AssetDatabase.LoadAssetAtPath<Texture2D>(path)==null)AssetDatabase.CopyAsset(Base+"Resources/Original/"+source+".png",path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        public static void BindCompletionCoins(GlitterApp app)
        {
            var page=app.completionPage.transform;var view=app.completionView;var balance=view.coinHeader.GetComponent<GlitterCompletionCoinBalance>();if(balance==null)balance=view.coinHeader.gameObject.AddComponent<GlitterCompletionCoinBalance>();balance.app=app;balance.background=(RectTransform)view.coinHeader.Find("Background");balance.icon=(RectTransform)view.coinHeader.Find("Coin");balance.amountClip=(RectTransform)view.coinHeader.Find("AmountClip");balance.amount=balance.amountClip.GetComponentInChildren<Text>();app.completionCoinBalance=balance;app.coinLabels=app.coinLabels.Where(label=>!label.transform.IsChildOf(page)).ToArray();
            view.rewardIcon=view.reward.Find("CoinIcon").GetComponent<Image>();view.rewardGlow=view.reward.Find("Glow").GetComponent<Image>();
            var root=Child(page,"CompletionCoinFlight",0,0,720,1280);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;root.SetAsLastSibling();if(root.GetComponent<CanvasRenderer>()==null)root.gameObject.AddComponent<CanvasRenderer>();var flight=root.GetComponent<GlitterCompletionCoinFlight>();if(flight==null)flight=root.gameObject.AddComponent<GlitterCompletionCoinFlight>();flight.app=app;flight.source=view.rewardIcon.rectTransform;flight.target=balance;flight.coinSheet=CompletionCoinTexture("effect/textures/jinbi","CompletionCoinSheet");flight.coinSize=64;flight.raycastTarget=false;flight.maskable=false;app.completionCoins=flight;
            var catalog=JsonUtility.FromJson<GlitterCompletionCoinCatalog>(Resources.Load<TextAsset>("Effects/CompletionCoins").text);var preset=catalog.effects.Single().emitters.Single();var particleTexture=CompletionCoinTexture("effect/textures/lh_lizi","CompletionCoinParticle");flight.arrivals=new GlitterRibbonParticleGraphic[10];
            for(int i=0;i<10;i++)
            {
                var rect=Child(root,"Arrival"+i.ToString("00"),0,0,720,1280);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;if(rect.GetComponent<CanvasRenderer>()==null)rect.gameObject.AddComponent<CanvasRenderer>();var emitter=rect.GetComponent<GlitterRibbonParticleGraphic>();if(emitter==null)emitter=rect.gameObject.AddComponent<GlitterRibbonParticleGraphic>();emitter.app=app;emitter.preset=preset;emitter.particleTexture=particleTexture;emitter.raycastTarget=false;emitter.maskable=false;emitter.material=null;flight.arrivals[i]=emitter;
            }
            balance.SetBalance(200);EditorUtility.SetDirty(app);EditorUtility.SetDirty(balance);EditorUtility.SetDirty(flight);EditorUtility.SetDirty(view);
        }
    }
}
