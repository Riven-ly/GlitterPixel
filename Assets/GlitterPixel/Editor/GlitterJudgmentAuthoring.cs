using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterFeedbackAuthoring
    {
        const string SpriteFolder=Base+"Resources/Effects/JudgmentSprites";
        [MenuItem("Glitter Pixel/Apply 18 judgment feedback")]
        public static void ApplyJudgment()
        {
            var prefab=PrefabUtility.LoadPrefabContents(Base+"Prefabs/GlitterPixelUI.prefab");BindJudgment(prefab.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(prefab,Base+"Prefabs/GlitterPixelUI.prefab");PrefabUtility.UnloadPrefabContents(prefab);
            BindJudgment(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("[GlitterPixel 18.4] Static judgment typography and four particle layers saved.");
        }
        static Sprite JudgmentSprite(string name,string file,RectInt cell,bool trim,Vector2 drawSize,out Rect ink)
        {
            string path=Base+"Resources/Original/assets/ui/judgment/"+file+".png";var imported=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var image=new Texture2D(2,2);image.LoadImage(File.ReadAllBytes(path));var pixels=image.GetPixels32();
            if(cell.width==0)cell=new RectInt(0,0,image.width,image.height);
            RectInt Used(byte alpha,RectInt region)
            {
                int x0=region.xMax,y0=region.yMax,x1=-1,y1=-1;
                for(int y=region.yMin;y<region.yMax;y++)for(int x=region.xMin;x<region.xMax;x++)if(pixels[y*image.width+x].a>=alpha){x0=Mathf.Min(x0,x);y0=Mathf.Min(y0,y);x1=Mathf.Max(x1,x);y1=Mathf.Max(y1,y);}
                return x1>=x0?new RectInt(x0,y0,x1-x0+1,y1-y0+1):region;
            }
            var region=trim?Used(1,cell):cell;var used=Used(128,region);if(drawSize==Vector2.zero)drawSize=region.size;
            ink=new Rect((used.x-region.x)/(float)region.width*drawSize.x,(region.yMax-used.yMax)/(float)region.height*drawSize.y,used.width/(float)region.width*drawSize.x,used.height/(float)region.height*drawSize.y);
            var sprite=Sprite.Create(imported,new Rect(region.position,region.size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;string asset=SpriteFolder+"/"+name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Sprite>(asset);if(existing==null){AssetDatabase.CreateAsset(sprite,asset);existing=sprite;}else{EditorUtility.CopySerialized(sprite,existing);Object.DestroyImmediate(sprite);EditorUtility.SetDirty(existing);}
            Object.DestroyImmediate(image);return existing;
        }
        static Image JudgmentImage(Transform parent,string name)
        {
            var rect=Child(parent,name,0,0,1,1);rect.pivot=new Vector2(.5f,.5f);var image=rect.GetComponent<Image>();if(image==null)image=rect.gameObject.AddComponent<Image>();image.raycastTarget=false;image.maskable=false;image.preserveAspect=false;image.color=Color.white;return image;
        }
        public static void BindJudgment(GlitterApp app)
        {
            if(!AssetDatabase.IsValidFolder(SpriteFolder))AssetDatabase.CreateFolder(Base+"Resources/Effects","JudgmentSprites");
            if(app.judgmentImage!=null&&app.judgmentImage.name=="Judgment")Object.DestroyImmediate(app.judgmentImage.gameObject);
            foreach(var old in app.GetComponentsInChildren<Text>(true).Where(t=>t.name=="JudgmentMultiplier").ToArray())Object.DestroyImmediate(old.gameObject);
            var page=Child(app.transform,"JudgmentFeedback",0,0,720,1280);page.anchorMin=Vector2.zero;page.anchorMax=Vector2.one;page.offsetMin=page.offsetMax=Vector2.zero;
            var canvas=page.GetComponent<Canvas>();if(canvas==null)canvas=page.gameObject.AddComponent<Canvas>();var serialized=new SerializedObject(canvas);serialized.FindProperty("m_OverrideSorting").boolValue=true;serialized.FindProperty("m_SortingOrder").intValue=35;serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(canvas);
            var feedback=page.GetComponent<GlitterJudgmentFeedback>();if(feedback==null)feedback=page.gameObject.AddComponent<GlitterJudgmentFeedback>();app.judgmentFeedback=feedback;
            var reference=Child(page,"Reference1080x1920",0,0,1080,1920);reference.anchorMin=reference.anchorMax=reference.pivot=new Vector2(.5f,.5f);reference.anchoredPosition=Vector2.zero;reference.localScale=Vector3.one*(2f/3);feedback.reference=reference;
            var effect=Child(reference,"Effect800x230",0,0,800,230);effect.anchorMin=effect.anchorMax=effect.pivot=new Vector2(.5f,.5f);effect.anchoredPosition=new Vector2(0,680);feedback.effect=effect;
            var content=Child(effect,"Content",0,0,800,230);content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,.5f);content.anchoredPosition=Vector2.zero;content.localScale=Vector3.one*.9f;feedback.content=content;
            var particles=content.GetComponent<GlitterJudgmentParticles>();if(particles==null)particles=content.gameObject.AddComponent<GlitterJudgmentParticles>();feedback.particles=particles;
            var data=GlitterJudgmentParticleData.Load();particles.layers=new GlitterJudgmentParticleLayer[4];string[] layers={"BackgroundAlpha","BackgroundAdditive","ForegroundAlpha","ForegroundAdditive"};
            for(int layer=0;layer<4;layer++)
            {
                int bucket=layer,capacity=data.recipes.Max(r=>r.items.Count(i=>i.bucket==bucket));var root=Child(content,layers[layer],0,0,800,230);var images=new RawImage[capacity];
                for(int i=0;i<capacity;i++)
                {
                    var rect=Child(root,"Particle"+i.ToString("00"),0,0,1,1);rect.pivot=new Vector2(.5f,.5f);var image=rect.GetComponent<RawImage>();if(image==null)image=rect.gameObject.AddComponent<RawImage>();image.raycastTarget=false;image.maskable=false;image.material=layer%2==1?AssetDatabase.LoadAssetAtPath<Material>(Base+"Materials/ParticlesAdditive.mat"):null;image.gameObject.SetActive(false);images[i]=image;
                }
                particles.layers[layer]=new GlitterJudgmentParticleLayer{images=images};
            }
            feedback.title=JudgmentImage(content,"Core");app.judgmentImage=feedback.title;
            var counter=Child(content,"TextGroup",0,0,1,1);counter.pivot=new Vector2(.5f,.5f);feedback.counter=counter;var opacity=counter.GetComponent<CanvasGroup>();if(opacity==null)opacity=counter.gameObject.AddComponent<CanvasGroup>();opacity.blocksRaycasts=false;opacity.interactable=false;opacity.alpha=0;feedback.counterOpacity=opacity;
            feedback.glyphs=new Image[11];for(int i=0;i<feedback.glyphs.Length;i++)feedback.glyphs[i]=JudgmentImage(counter,"Glyph"+i.ToString("00"));
            string[] names={"great","excellent","awesome","amazing","perfect","unbelievable"};Vector2[] sizes={new Vector2(455,201),new Vector2(649,203),new Vector2(679,201),new Vector2(618,226),new Vector2(555,205),new Vector2(866,207)};
            feedback.titles=new Sprite[6];feedback.titleInks=new Rect[6];for(int i=0;i<6;i++)feedback.titles[i]=JudgmentSprite(names[i],"img_judgment_"+names[i],default,i==5,sizes[i],out feedback.titleInks[i]);
            feedback.multiply=JudgmentSprite("multiply","img_judgment_x",default,true,new Vector2(204,219),out feedback.multiplyInk);feedback.digits=new Sprite[10];feedback.digitInks=new Rect[10];
            for(int i=0;i<10;i++)feedback.digits[i]=JudgmentSprite("digit"+i,"img_judgment_digits",new RectInt(i*61,0,61,72),true,Vector2.zero,out feedback.digitInks[i]);
            feedback.title.sprite=feedback.titles[0];feedback.title.rectTransform.sizeDelta=sizes[0];feedback.title.rectTransform.anchoredPosition=new Vector2(400,-115);
            content.Find(layers[0]).SetSiblingIndex(0);content.Find(layers[1]).SetSiblingIndex(1);feedback.title.transform.SetSiblingIndex(2);counter.SetSiblingIndex(3);content.Find(layers[2]).SetSiblingIndex(4);content.Find(layers[3]).SetSiblingIndex(5);
            page.gameObject.SetActive(false);EditorUtility.SetDirty(app);EditorUtility.SetDirty(feedback);EditorUtility.SetDirty(particles);
        }
    }
}
