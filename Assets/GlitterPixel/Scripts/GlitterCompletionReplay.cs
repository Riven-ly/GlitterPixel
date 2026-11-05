using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterCompletionReplay : MonoBehaviour
    {
        public RawImage display;
        [SerializeField] Material gemTemplate,yarnTemplate,shimmerTemplate;
        GlitterBoard board;
        int[] positions=Array.Empty<int>();
        bool[] colored;
        Color32[] colors,data;
        Texture2D colorTexture,stateTexture,idleTexture,starTexture;
        Material material;
        RenderTexture target;
        GlitterShimmerSurface surface;
        bool initialized,layoutDirty,paused;
        double replayStarted;
        string skin;
        public bool Playing {get;private set;}
        public int ActivatedCount {get;private set;}
        public int RenderCount {get;private set;}
        public Vector2Int RenderSize=>target==null?Vector2Int.zero:new Vector2Int(target.width,target.height);
        public Material PreviewMaterial=>material;
        public Texture2D PreviewColors=>colorTexture;
        public Texture2D PreviewStates=>stateTexture;
        public RenderTexture Image=>target;
        public float SurfaceClock=>surface==null?0:surface.Clock;
        public double ReplayAge=>Now-replayStarted;
        public string GemVariant {get;private set;}="single";
        static double Now=>Math.Floor(Time.realtimeSinceStartupAsDouble*1000)/1000;
        Texture2D Texture(int width,int height,string name)=>new Texture2D(width,height,TextureFormat.RGBA32,false,true){name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        int Index(int cell)=>(board.Height-1-cell/board.Width)*board.Width+cell%board.Width;
        public void Initialize(GlitterBoard source,IList<int> order,string style,string gemVariant="single")
        {
            if(source==null)throw new ArgumentNullException(nameof(source));
            var sourceMaterial=style=="yarn"?yarnTemplate:style=="shimmer"?shimmerTemplate:gemTemplate;
            if(sourceMaterial==null)throw new InvalidOperationException("The completion replay prefab is missing its "+style+" material template.");
            GemVariant=gemVariant??"single";
            Release();board=source;skin=style;positions=order.ToArray();colored=new bool[board.Groups.Length];colors=new Color32[board.Width*board.Height*2];data=new Color32[board.Width*board.Height];
            colorTexture=Texture(board.Width,board.Height*2,"Completion color planes");stateTexture=Texture(board.Width,board.Height,"Completion cell states");idleTexture=Texture(board.Width,board.Height,"Completion idle fill states");starTexture=Texture(board.Width,board.Height,"Completion independent stars");
            var idle=new Color32[board.Groups.Length];for(int i=0;i<idle.Length;i++)idle[i]=new Color32(255,0,0,255);idleTexture.SetPixels32(idle);idleTexture.Apply(false);
            material=new Material(sourceMaterial){name="Independent completion "+style};material.DisableKeyword("UNITY_UI_CLIP_RECT");material.SetFloat("_SrcBlend",1);material.SetFloat("_DstBlend",0);material.SetFloat("_StencilComp",8);material.SetFloat("_Stencil",0);
            ConfigureStyle(source,style);
            material.SetTexture("main_tex",colorTexture);material.SetTexture("pixel_data_tex",stateTexture);if(material.HasProperty("fill_progress_tex"))material.SetTexture("fill_progress_tex",idleTexture);material.SetFloat("scale",1);material.SetFloat("alpha_multiplier",.95f);material.SetFloat("using_property_on",0);material.SetVector("flashing_pixel",new Vector4(-1,-1,0,0));material.SetFloat("flashing_intensity",0);material.SetFloat("hint_pulse_on",0);material.SetFloat("settle_pending",0);material.SetFloat("board_color_planes",2);material.SetVector("board_viewport_uv_rect",new Vector4(0,0,1,1));
            var filled=new List<int>();for(int i=0;i<board.Groups.Length;i++)if(board.Groups[i]>=0){filled.Add(i);colored[i]=true;}Upload();
            if(style=="shimmer"){material.SetFloat("shimmer_group_index",-1);material.SetFloat("shimmer_group_strength",0);material.SetFloat("shimmer_wave",-1);material.SetFloat("shimmer_wave_tail",0);surface=new GlitterShimmerSurface(board,filled,starTexture,material);}
            initialized=true;Playing=false;ActivatedCount=positions.Length;RenderCount=0;layoutDirty=true;ResizeAndRender();
        }
        void ConfigureStyle(GlitterBoard source,string style)
        {
            material.SetVector("board_size",new Vector4(source.Width,source.Height,0,0));
            material.SetColor("dynamic_color",new Color(110/255f,110/255f,110/255f,1));
            material.SetFloat("digit_scale",.8f);
            StyleTexture("digit_tex","assets/textures/cell_digits_atlas");
            if(style=="gem")
            {
                StyleTexture("palette_gem_bg_tex","assets/ui/gameplay/img_baoshi_di");
                StyleTexture("palette_gem_highlight_tex","assets/ui/gameplay/img_baoshi");
                StyleTexture("splash_tex","assets/textures/grid_fill_splash_atlas");
                StyleTexture("group_complete_splash_tex","assets/textures/group_complete_splash");
                material.SetFloat("splash_scale",2.4f);material.SetFloat("group_splash_scale",2.4f);
            }
            else if(style=="yarn")
            {
                StyleTexture("knit_style_tex","assets/skins/yarn/board/yarn_stitch_atlas");
                StyleTexture("knit_style_dark_tex","assets/skins/yarn/board/yarn_stitch_dark_atlas");
                StyleTexture("knit_highlight_tex","assets/skins/yarn/board/yarn_stitch_highlight_atlas");
                StyleTexture("feather_cover_tex","assets/skins/yarn/board/yarn_fill_cover");
                material.SetFloat("yarn_group_complete_index",-1);material.SetFloat("yarn_group_complete_frame",-1);material.SetFloat("yarn_wave_elapsed",-1);
            }
            else if(style=="shimmer")
            {
                StyleTexture("shimmer_noise_distance","assets/skins/shimmer/shimmer_noise_distance_atlas");
                StyleTexture("shimmer_star_tex","assets/skins/shimmer/shimmer_star");
            }
        }
        void StyleTexture(string property,string path)
        {
            if(!material.HasProperty(property))return;
            var texture=GlitterAssets.Texture(path);
            if(!texture)throw new InvalidOperationException("Completion replay texture is missing: "+path);
            material.SetTexture(property,texture);
        }
        void Upload()
        {
            for(int cell=0;cell<board.Groups.Length;cell++)
            {
                int group=board.Groups[cell],index=Index(cell);Color32 original=board.Colors[cell];byte gray=(byte)Mathf.Clamp(120+(int)(135*(.2126*original.r+.7152*original.g+.0722*original.b)/255.0),0,255);
                colors[index]=group<0?new Color32():original;colors[index+board.Width*board.Height]=group<0?new Color32():colored[cell]?original:new Color32(gray,gray,gray,original.a);data[index]=group<0?new Color32():new Color32((byte)group,colored[cell]?(byte)0:(byte)128,0,255);
            }
            colorTexture.SetPixels32(colors);colorTexture.Apply(false);stateTexture.SetPixels32(data);stateTexture.Apply(false);
        }
        public void Replay()
        {
            if(!initialized||positions.Length==0)return;Array.Clear(colored,0,colored.Length);Upload();surface?.ClearCells();ActivatedCount=0;replayStarted=Now+.05;Playing=true;Render();
        }
        void Update()
        {
            if(!initialized)return;bool dirty=false;
            if(Playing&&Now>=replayStarted)
            {
                double progress=Math.Min(1,Math.Max(0,(Now-replayStarted)/2));int count=progress>=1?positions.Length:(int)Math.Floor(progress*positions.Length);int before=ActivatedCount;
                while(ActivatedCount<count)colored[positions[ActivatedCount++]]=true;
                if(ActivatedCount>before){Upload();if(surface!=null)surface.AddCells(new ArraySegment<int>(positions,before,ActivatedCount-before),false);dirty=true;}
                if(ActivatedCount>=positions.Length)Playing=false;
            }
            if(surface!=null&&!paused){surface.Tick(Time.unscaledDeltaTime);dirty=true;}
            if(layoutDirty)ResizeAndRender();else if(dirty)Render();
        }
        void OnRectTransformDimensionsChange()=>layoutDirty=true;
        void OnApplicationPause(bool value)=>paused=value;
        void ResizeAndRender()
        {
            var rect=((RectTransform)transform).rect;float scale=skin=="shimmer"?1:2;int width=Mathf.Max(1,Mathf.FloorToInt(rect.width*scale+.5f)),height=Mathf.Max(1,Mathf.FloorToInt(rect.height*scale+.5f));
            if(target!=null){target.Release();Destroy(target);}target=new RenderTexture(width,height,0,RenderTextureFormat.ARGB32){name="Completion supersampled viewport",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};target.Create();display.material=null;display.texture=target;display.uvRect=new Rect(0,0,1,1);display.rectTransform.sizeDelta=rect.size;display.rectTransform.anchoredPosition=Vector2.zero;layoutDirty=false;Render();
        }
        void Render()
        {
            var previous=RenderTexture.active;Graphics.SetRenderTarget(target);GL.Clear(true,true,Color.clear);GL.PushMatrix();GL.LoadPixelMatrix(0,target.width,target.height,0);material.SetPass(0);float fit=Mathf.Min(target.width/(float)board.Width,target.height/(float)board.Height),width=board.Width*fit,height=board.Height*fit,x=(target.width-width)*.5f,y=(target.height-height)*.5f;
            GL.Begin(GL.QUADS);GL.Color(Color.white);GL.TexCoord2(0,0);GL.Vertex3(x,y,0);GL.TexCoord2(1,0);GL.Vertex3(x+width,y,0);GL.TexCoord2(1,1);GL.Vertex3(x+width,y+height,0);GL.TexCoord2(0,1);GL.Vertex3(x,y+height,0);GL.End();GL.PopMatrix();RenderTexture.active=previous;RenderCount++;
        }
        public void Release()
        {
            initialized=Playing=false;surface?.Cancel();surface=null;foreach(var texture in new[]{colorTexture,stateTexture,idleTexture,starTexture})if(texture!=null)Destroy(texture);colorTexture=stateTexture=idleTexture=starTexture=null;if(material!=null)Destroy(material);material=null;if(target!=null){target.Release();Destroy(target);}target=null;if(display!=null)display.texture=null;board=null;positions=Array.Empty<int>();ActivatedCount=0;
        }
        void OnDisable()=>Release();
        void OnDestroy()=>Release();
    }
}
