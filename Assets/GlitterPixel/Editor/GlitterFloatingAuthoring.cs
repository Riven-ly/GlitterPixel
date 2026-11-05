using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor.Compilation;

namespace GlitterPixel.Editor
{
    public static class GlitterFloatingAuthoring
    {
        const string Base="Assets/GlitterPixel/";
        [MenuItem("Glitter Pixel/Apply 15 direct rewards")]
        public static void Apply()
        {
            string path=Base+"Prefabs/GlitterPixelUI.prefab";var root=PrefabUtility.LoadPrefabContents(path);BindDefaults(root.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            BindDefaults(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[GlitterPixel 15] Static source floating hint and direct-claim presentation saved.");
        }
        [MenuItem("Glitter Pixel/Observe 15 genuine floating sample")]
        public static void Observe()
        {var app=Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().PrepareFloatingSample(app);}
        [System.Serializable] class SdkAudit
        {public string[] playerAssemblies,projectPlugins,networkSources;public string unityConnect;public string note;}
        [MenuItem("Glitter Pixel/Audit 15 runtime dependencies")]
        public static void Audit()
        {
            var assemblies=CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies).Select(a=>a.name).OrderBy(s=>s).ToArray();
            var plugins=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/")&&new[]{".aar",".jar",".so",".dll"}.Contains(Path.GetExtension(p).ToLowerInvariant())).ToArray();
            var networking=Directory.GetFiles("Assets/GlitterPixel/Scripts","*.cs").Where(p=>System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(p),@"\b(UnityWebRequest|HttpClient|WebClient|System\.Net|Advertisement|CompanySDK|AdMob|Firebase)\b")).ToArray();
            File.WriteAllText("work/glitter-pixel/verification/15-runtime-dependencies.json",JsonUtility.ToJson(new SdkAudit{playerAssemblies=assemblies,projectPlugins=plugins,networkSources=networking,unityConnect=File.ReadAllText("ProjectSettings/UnityConnectSettings.asset"),note="Player assembly input excluding tests; final binary contents belong to build delivery. UnitySkills Editor-only. Built-in analytics/ads/purchasing disabled in project settings."},true));
            Debug.Log("[GlitterPixel 15] Runtime dependency inputs recorded.");
        }
        static RectTransform Child(Transform parent,string name)
        {
            var found=parent.Find(name);if(found!=null)return (RectTransform)found;
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);return r;
        }
        static void Rect(RectTransform r,float x,float y,float width,float height,bool centered=false)
        {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=centered?new Vector2(.5f,.5f):new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,height);}
        static Sprite Sprite(string path)=>AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/"+path+".png");
        public static void BindDefaults(GlitterApp app)
        {
            var controller=app.GetComponent<GlitterFloatingHint>();if(controller==null)controller=app.gameObject.AddComponent<GlitterFloatingHint>();controller.app=app;app.floatingController=controller;
            var card=(RectTransform)app.floatingHint.transform;controller.card=card;Rect(card,18,144,112,112);card.localScale=Vector3.one;
            var hit=card.GetComponent<Image>();hit.sprite=null;hit.color=Color.clear;hit.raycastTarget=true;
            var button=card.GetComponent<Button>();button.transition=Selectable.Transition.None;button.onClick=new Button.ButtonClickedEvent();UnityEventTools.AddPersistentListener(button.onClick,app.ClaimFloatingHint);
            var backdrop=Child(card,"CircleBackdrop");Rect(backdrop,56,56,112,112,true);backdrop.SetAsFirstSibling();var back=backdrop.GetComponent<GlitterFloatingGraphic>();if(back==null)back=backdrop.gameObject.AddComponent<GlitterFloatingGraphic>();back.countdown=false;back.raycastTarget=false;
            var icon=Child(card,"Hint");Rect(icon,56,56,98/1.2f,98/1.2f,true);var image=icon.GetComponent<Image>();if(image==null)image=icon.gameObject.AddComponent<Image>();image.sprite=Sprite("assets/ui/gameplay/tools/hint");image.raycastTarget=false;controller.icon=icon;
            var timer=Child(card,"Timer");Rect(timer,56,56,98,98,true);var old=timer.GetComponent<Image>();if(old!=null)Object.DestroyImmediate(old);
            var ring=timer.GetComponent<GlitterFloatingGraphic>();if(ring==null)ring=timer.gameObject.AddComponent<GlitterFloatingGraphic>();ring.countdown=true;ring.progress=0;ring.raycastTarget=false;controller.ring=app.floatingHintRing=ring;timer.SetAsLastSibling();
            var badge=Child(card,"RewardBadge");Rect(badge,76,8,28,30);var badgeImage=badge.GetComponent<Image>();if(badgeImage==null)badgeImage=badge.gameObject.AddComponent<Image>();badgeImage.sprite=Sprite("assets/ui/gameplay/img_hongdian");badgeImage.raycastTarget=false;
            var amount=app.floatingHintAmount;
            if(amount==null){var label=Child(badge,"RewardCount");amount=label.gameObject.AddComponent<Text>();amount.font=AssetDatabase.LoadAssetAtPath<Font>(Base+"Resources/Original/assets/fonts/XQFont-3.ttf");}
            amount.transform.SetParent(badge,false);amount.gameObject.name="RewardCount";Rect(amount.rectTransform,0,0,28,30);amount.fontSize=17;amount.color=Color.white;amount.text="+2";amount.alignment=TextAnchor.MiddleCenter;amount.alignByGeometry=false;amount.verticalOverflow=VerticalWrapMode.Overflow;amount.raycastTarget=false;
            foreach(var outline in amount.GetComponents<Outline>())Object.DestroyImmediate(outline);var stroke=amount.GetComponent<GlitterTextOutline>();if(stroke==null)stroke=amount.gameObject.AddComponent<GlitterTextOutline>();stroke.stroke=new Color32(167,48,54,255);stroke.radius=1;app.floatingHintAmount=amount;
            // Direct claiming replaces the advertisement presentation as requested.
            app.economyView.freeIcon.gameObject.SetActive(false);app.economyView.LayoutPurchase(true);
            app.floatingHint.SetActive(false);EditorUtility.SetDirty(controller);EditorUtility.SetDirty(app);
        }
    }
}
