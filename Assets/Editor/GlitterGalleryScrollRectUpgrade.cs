using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace GlitterPixel.Editor
{
    public static class GlitterGalleryScrollRectUpgrade
    {
        const string PrefabPath="Assets/Resources/UI/Panel/GlitterGalleryPanelController.prefab";

        [MenuItem("Glitter Pixel/Verification/Use native Gallery ScrollRect")]
        static void RunMenu()=>Debug.Log(Run());

        public static string Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)
                throw new InvalidOperationException("Convert the gallery in stable Edit mode.");
            GameObject contents=null;
            try
            {
                contents=PrefabUtility.LoadPrefabContents(PrefabPath);
                var view=contents.GetComponentInChildren<GlitterGalleryView>(true);
                if(!view||!view.viewport||!view.content)throw new InvalidOperationException("Gallery viewport or content is missing.");
                var bar=view.viewport.Find("VScrollBar") as RectTransform;
                var handle=bar?bar.Find("Grabber") as RectTransform:null;
                if(!bar||!handle)throw new InvalidOperationException("Gallery scrollbar artwork is missing.");

                var native=view.viewport.GetComponent<ScrollRect>();
                if(!native)native=view.viewport.gameObject.AddComponent<ScrollRect>();
                native.enabled=false;
                var scrollbar=bar.GetComponent<Scrollbar>();
                if(!scrollbar)scrollbar=bar.gameObject.AddComponent<Scrollbar>();
                foreach(var custom in bar.GetComponentsInChildren<GlitterGalleryPanel>(true))
                    Object.DestroyImmediate(custom);
                var track=bar.GetComponent<Image>();
                if(!track)track=bar.gameObject.AddComponent<Image>();
                var handleGraphic=handle.GetComponent<Image>();
                if(!handleGraphic)handleGraphic=handle.gameObject.AddComponent<Image>();
                track.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
                handleGraphic.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                track.type=handleGraphic.type=Image.Type.Sliced;track.color=Color.white;
                track.raycastTarget=true;handleGraphic.raycastTarget=true;handleGraphic.color=Color.white;
                handle.sizeDelta=Vector2.zero;handle.anchoredPosition=Vector2.zero;handle.pivot=new Vector2(.5f,.5f);
                scrollbar.handleRect=handle;scrollbar.targetGraphic=handleGraphic;
                scrollbar.direction=Scrollbar.Direction.BottomToTop;
                scrollbar.navigation=new Navigation{mode=Navigation.Mode.None};
                scrollbar.transition=Selectable.Transition.ColorTint;
                scrollbar.colors=ColorBlock.defaultColorBlock;
                scrollbar.numberOfSteps=0;scrollbar.value=1;

                native.content=view.content;native.viewport=view.viewport;
                native.horizontal=false;native.vertical=true;
                native.movementType=ScrollRect.MovementType.Clamped;
                native.inertia=true;native.decelerationRate=.135f;native.scrollSensitivity=120;
                native.horizontalScrollbar=null;native.verticalScrollbar=scrollbar;
                native.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
                native.verticalScrollbarSpacing=0;

                var serialized=new SerializedObject(view);
                serialized.FindProperty("scroll").objectReferenceValue=native;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                foreach(var legacy in view.viewport.GetComponents<MonoBehaviour>().Where(component=>component&&component.GetType().FullName=="GlitterPixel.GlitterGalleryScroll").ToArray())
                    Object.DestroyImmediate(legacy);
                native.enabled=true;
                if(native.onValueChanged.GetPersistentEventCount()!=0||scrollbar.onValueChanged.GetPersistentEventCount()!=0)
                    throw new InvalidOperationException("Gallery scrolling events must be bound by code.");
                if(bar.GetComponentsInChildren<GlitterGalleryPanel>(true).Length!=0||scrollbar.targetGraphic!=handle.GetComponent<Image>())
                    throw new InvalidOperationException("Gallery scrollbar graphics must use native Images.");
                PrefabUtility.SaveAsPrefabAsset(contents,PrefabPath,out bool saved);
                if(!saved)throw new InvalidOperationException("Cannot save native gallery scrolling.");
                return "{\"saved\":true,\"nativeScrollRects\":1,\"nativeScrollbars\":1,\"nativeScrollbarImages\":2,\"customScrollbarGraphics\":0,\"cardTemplates\":"+view.cards.Length+"}";
            }
            finally{if(contents)PrefabUtility.UnloadPrefabContents(contents);}
        }
    }
}
