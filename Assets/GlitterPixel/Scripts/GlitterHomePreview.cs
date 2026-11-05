using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterHomePreview : MonoBehaviour
    {
        public RawImage image;
        public RectTransform slot;
        public Material gemTemplate,yarnTemplate,shimmerTemplate;
        public Material PreviewMaterial {get;private set;}
        public Texture2D ProgressTexture {get;private set;}
        public Texture2D ColoredMask {get;private set;}
        public string Skin {get;private set;}
        public float SurfaceClock=>surface?.Clock??0;
        public int ColoredCount {get;private set;}
        Texture2D stars;GlitterShimmerSurface surface;Vector2Int boardSize;bool paused;
        static Texture2D Texture(int w,int h,string name)=>new Texture2D(w,h,TextureFormat.RGBA32,false,true){name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        public void Initialize(GlitterState state,string skin)
        {
            Release();Skin=skin;var board=state.Board;int w=board.Width,h=board.Height;boardSize=new Vector2Int(w,h);ProgressTexture=Texture(w,h,"Home progress");ColoredMask=Texture(w,h,"Home colored mask");var colors=new Color32[w*h];var mask=new Color32[w*h];var cells=new List<int>();ColoredCount=0;
            for(int i=0;i<board.Groups.Length;i++)
            {
                int at=(h-1-i/w)*w+i%w;if(board.Groups[i]<0)continue;var color=board.Colors[i];bool filled=state.Arrived[i];byte gray=(byte)Math.Max(0,Math.Min(255,120+(int)(135*(.2126*color.r+.7152*color.g+.0722*color.b)/255.0)));colors[at]=filled?color:new Color32(gray,gray,gray,color.a);mask[at]=new Color32(filled?(byte)255:(byte)0,0,0,255);if(filled){ColoredCount++;cells.Add(i);}
            }
            ProgressTexture.SetPixels32(colors);ProgressTexture.Apply(false);ColoredMask.SetPixels32(mask);ColoredMask.Apply(false);PreviewMaterial=new Material(skin=="gem"?gemTemplate:skin=="yarn"?yarnTemplate:shimmerTemplate);PreviewMaterial.name="Home "+skin+" progress";PreviewMaterial.SetTexture("progress_tex",ProgressTexture);PreviewMaterial.SetTexture("colored_mask_tex",ColoredMask);PreviewMaterial.SetVector("board_size",new Vector4(w,h,0,0));image.texture=ProgressTexture;image.material=PreviewMaterial;image.uvRect=new Rect(0,1,1,-1);
            if(skin=="shimmer"){stars=Texture(w,h,"Home Shimmer star states");surface=new GlitterShimmerSurface(board,cells,stars,PreviewMaterial);}Layout();
        }
        public void Layout(){if(boardSize.x==0)return;float fit=Mathf.Min(slot.rect.width/boardSize.x,slot.rect.height/boardSize.y);image.rectTransform.sizeDelta=new Vector2(boardSize.x,boardSize.y)*fit;image.rectTransform.anchoredPosition=Vector2.zero;}
        void Update(){if(!paused&&surface!=null)surface.Tick(Time.unscaledDeltaTime);}
        void OnApplicationPause(bool value)=>paused=value;
        void OnDisable()=>Release();
        void OnDestroy()=>Release();
        void Release()
        {
            surface?.Cancel();surface=null;if(ProgressTexture!=null)Destroy(ProgressTexture);if(ColoredMask!=null)Destroy(ColoredMask);if(stars!=null)Destroy(stars);if(PreviewMaterial!=null)Destroy(PreviewMaterial);ProgressTexture=ColoredMask=stars=null;PreviewMaterial=null;ColoredCount=0;if(image!=null){image.texture=null;image.material=null;}
        }
    }
}
