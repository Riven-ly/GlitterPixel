using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterBoardView : MonoBehaviour
    {
        public RawImage image;
        public RectTransform viewport;
        public Material gemBoardTemplate,yarnBoardTemplate,shimmerBoardTemplate;
        public GlitterState State { get; private set; }
        public Material DisplayMaterial { get; private set; }
        public string Skin { get; private set; } = "yarn";
        public float Zoom = 1, MaxZoom = 8;
        public Vector2 Pan;
        public int Selected = -1, HintTarget = -1;
        public bool Highlight = true, ToolArmed, Preview;
        public bool SurfacePaused;
        public event Action<int> ShimmerGroupStarted;
        public event Action<bool> ZoomButtonStateChanged;
        bool shouldResetZoom;
        public bool HasGroupFeedback=>shimmerGroups.Count>0;
        public bool HasFillAnimation=>cellEffects.Count>0||groupEffects.Count>0;
        public int GroupFeedbackVersion {get;private set;}
        public bool GroupFeedbackPending(int group)=>shimmerGroups.Contains(group);
        public float HintStarted;
        Color32? hintPulseColor;
        public float CellSize => State == null ? 1 : BaseCell * Zoom;
        public float BaseCell => State == null ? 1 : Mathf.Min(viewport.rect.width / State.Board.Width, viewport.rect.height / State.Board.Height);
        public bool Moving { get; private set; }
        public float TargetZoom=>zoomGoal;
        public bool IsHintMove => Moving&&hintEase;
        public bool ButtonZoomActive=>Moving&&logZoom;
        public bool Rebounding { get; private set; }
        public bool ShouldResetZoom => ButtonZoomActive||Zoom>=Mathf.Min(Mathf.Max(1.05f,Mathf.Min(2.5f,MaxZoom)),MaxZoom)-.0001f&&Zoom>1.0001f;
        Texture2D colors, data, progress, stars;
        Color32[] colorBytes, dataBytes, progressBytes;
        bool dataDirty, arrivalsDirty, dataRefreshQueued;
        Canvas.WillRenderCanvases dataRefreshCallback;
        readonly Dictionary<int, float> cellEffects = new Dictionary<int, float>();
        readonly Dictionary<int, float> groupEffects = new Dictionary<int, float>();
        int[] completionCells=Array.Empty<int>();
        float[] completionDelays=Array.Empty<float>();
        double completionSweepStarted;
        public float CompletionSweepElapsed=>Skin=="shimmer"?surface.Clock-shimmerSweepAt:(float)(Math.Floor(Time.realtimeSinceStartupAsDouble*1000)/1000-completionSweepStarted);
        GlitterShimmerSurface surface;
        readonly Queue<int> shimmerGroups=new Queue<int>();
        float shimmerGroupAt=-1,shimmerSweepAt;
        int shimmerGroup=-1;
        bool sweepActive;
        readonly List<int> remove = new List<int>();
        float groupStarted = -100, sweepStarted = -100, sweepDuration;
        int waveMin,waveSpan;
        int groupIndex = -1;
        float fromZoom, toZoom, moveStarted, moveDuration;
        Vector2 fromPan, toPan;
        bool hintEase, logZoom,linearMove;
        float moveRenderInterval,lastMoveRender;
        Action afterMove;
        Vector2 rawPan,reboundFrom,reboundTo;
        float reboundAt,zoomGoal=1,zoomVelocity;
        bool elastic,pinching,wheelZoom,resetZoomMotion;

        public void Initialize(GlitterState state, string skin)
        {
            Release(); State = state; Zoom = zoomGoal = 1; Pan = rawPan = Vector2.zero; MaxZoom = state.Board.Width / 8f;
            Rebounding=elastic=pinching=wheelZoom=Moving=false;zoomVelocity=0;
            int w = state.Board.Width, h = state.Board.Height;
            colors = NewTexture(w, h * 2, "Board color planes"); data = NewTexture(w,h,"Board cell states");
            progress = NewTexture(w,h,"Board reveal progress"); stars = NewTexture(w,h,"Shimmer star states");
            colorBytes = new Color32[w*h*2]; dataBytes = new Color32[w*h]; progressBytes = new Color32[w*h];
            for(int i=0;i<progressBytes.Length;i++)progressBytes[i]=new Color32(255,0,0,255);
            progress.SetPixels32(progressBytes);progress.Apply(false);
            image.uvRect = new Rect(0,1,1,-1); image.texture = colors;
            ChangeSkin(skin);ApplyTransform();
            NotifyZoomButtonState();
        }
        Texture2D NewTexture(int w,int h,string label) => new Texture2D(w,h,TextureFormat.RGBA32,false,true)
            { name=label,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };

        public void ChangeSkin(string skin)
        {
            surface?.Cancel();
            surface=null;shimmerGroups.Clear();shimmerGroup=-1;shimmerGroupAt=-1;
            if(DisplayMaterial!=null)Destroy(DisplayMaterial);
            Skin=skin;DisplayMaterial=new Material(skin=="gem"?gemBoardTemplate:skin=="shimmer"?shimmerBoardTemplate:yarnBoardTemplate);
            DisplayMaterial.name="Live "+skin+" board";image.material=DisplayMaterial;
            DisplayMaterial.SetTexture("main_tex",colors); DisplayMaterial.SetTexture("pixel_data_tex",data);
            DisplayMaterial.SetTexture("digit_tex",GlitterAssets.Texture("assets/textures/cell_digits_atlas"));
            if(DisplayMaterial.HasProperty("fill_progress_tex"))DisplayMaterial.SetTexture("fill_progress_tex",progress);
            DisplayMaterial.SetFloat("board_color_planes",2); DisplayMaterial.SetVector("board_size",new Vector4(State.Board.Width,State.Board.Height,0,0));
            DisplayMaterial.SetVector("board_viewport_uv_rect",new Vector4(0,0,1,1));
            DisplayMaterial.SetColor("dynamic_color",new Color(110/255f,110/255f,110/255f,1));
            DisplayMaterial.SetFloat("digit_scale",.8f);DisplayMaterial.SetFloat("max_scale",MaxZoom);
            if(skin=="gem")
            {
                SetTexture("palette_gem_bg_tex","assets/ui/gameplay/img_baoshi_di");SetTexture("palette_gem_highlight_tex","assets/ui/gameplay/img_baoshi");
                SetTexture("splash_tex","assets/textures/grid_fill_splash_atlas");SetTexture("group_complete_splash_tex","assets/textures/group_complete_splash");
                DisplayMaterial.SetFloat("splash_scale",2.4f);DisplayMaterial.SetFloat("group_splash_scale",2.4f);
            }
            if(skin=="yarn")
            {
                SetTexture("knit_style_tex","assets/skins/yarn/board/yarn_stitch_atlas");SetTexture("knit_style_dark_tex","assets/skins/yarn/board/yarn_stitch_dark_atlas");
                SetTexture("knit_highlight_tex","assets/skins/yarn/board/yarn_stitch_highlight_atlas");SetTexture("feather_cover_tex","assets/skins/yarn/board/yarn_fill_cover");
                DisplayMaterial.SetFloat("yarn_group_complete_index",-1);DisplayMaterial.SetFloat("yarn_group_complete_frame",-1);DisplayMaterial.SetFloat("yarn_wave_elapsed",-1);
            }
            if(skin=="shimmer")
            {
                SetTexture("shimmer_noise_distance","assets/skins/shimmer/shimmer_noise_distance_atlas");SetTexture("shimmer_star_tex","assets/skins/shimmer/shimmer_star");
                surface=new GlitterShimmerSurface(State,stars,DisplayMaterial);
            }
            cellEffects.Clear();groupEffects.Clear();groupIndex=-1;sweepStarted=-100;sweepActive=false;
            for(int i=0;i<progressBytes.Length;i++)progressBytes[i]=new Color32(255,0,0,255);progress.SetPixels32(progressBytes);progress.Apply(false);ClearHint();RefreshData();
        }
        void SetTexture(string key,string path)
        {
            var tex=GlitterAssets.Texture(path);
            if(tex==null)Debug.LogError("Missing original texture: "+path);else DisplayMaterial.SetTexture(key,tex);
        }
        public void MarkDirty()
        {
            if(State==null||colors==null)return;
            dataDirty=true;QueueDataRefresh();
        }
        void QueueDataRefresh()
        {
            if((!dataDirty&&!arrivalsDirty)||dataRefreshQueued||!isActiveAndEnabled)return;
            if(dataRefreshCallback==null)dataRefreshCallback=FlushDataRefresh;
            Canvas.preWillRenderCanvases+=dataRefreshCallback;dataRefreshQueued=true;
        }
        void CancelDataRefresh()
        {
            if(!dataRefreshQueued)return;
            Canvas.preWillRenderCanvases-=dataRefreshCallback;dataRefreshQueued=false;
        }
        void FlushDataRefresh()
        {
            CancelDataRefresh();
            if(dataDirty)RefreshData();
            else if(arrivalsDirty)UploadCellTextures();
        }
        void OnEnable()=>QueueDataRefresh();
        void OnDisable()=>CancelDataRefresh();
        int TextureIndex(int i) => (State.Board.Height-1-i/State.Board.Width)*State.Board.Width+i%State.Board.Width;
        public void RefreshData()
        {
            CancelDataRefresh();dataDirty=false;
            if(State==null || colors==null)return;
            int w=State.Board.Width,h=State.Board.Height;
            for(int i=0;i<State.Board.Groups.Length;i++)
            {
                int x=i%w,y=i/w,g=State.Board.Groups[i];Color32 c=State.Board.Colors[i];
                byte gray=(byte)Mathf.Clamp(120+(int)(135*(.2126*c.r+.7152*c.g+.0722*c.b)/255.0),0,255);
                var shown=g<0?new Color32(0,0,0,0):State.Arrived[i]?c:new Color32(gray,gray,gray,c.a);
                colorBytes[(2*h-1-y)*w+x]=shown;colorBytes[(h-1-y)*w+x]=g<0?new Color32():c;
                byte mode=State.Arrived[i]?(byte)0:State.Committed[i]?(byte)192:Highlight&&g==Selected&&!ToolArmed?(byte)255:(byte)128;
                dataBytes[(h-1-y)*w+x] = g < 0 ? default :
                    new Color32((byte)g, mode, mode == 255 ? SelectionBoundary(x, y) : (byte)0, 255);
            }
            UploadCellTextures();
        }
        // Cache the outline on state changes so all three board shaders can use it
        // without sampling neighbouring cells per fragment. See BoardSelectionGlow.cginc.
        byte SelectionBoundary(int x, int y)
        {
            bool Outside(int nx, int ny)
            {
                int cell = State.Board.Index(nx, ny);
                return !State.CanFill(cell) || State.Board.Groups[cell] != Selected;
            }

            byte mask = 0;
            if (Outside(x - 1, y)) mask |= 1;
            if (Outside(x + 1, y)) mask |= 2;
            if (Outside(x, y - 1)) mask |= 4;
            if (Outside(x, y + 1)) mask |= 8;
            if (Outside(x - 1, y - 1)) mask |= 16;
            if (Outside(x + 1, y - 1)) mask |= 32;
            if (Outside(x - 1, y + 1)) mask |= 64;
            if (Outside(x + 1, y + 1)) mask |= 128;
            return mask;
        }
        void UploadCellTextures()
        {
            arrivalsDirty = false;
            colors.SetPixels32(colorBytes);colors.Apply(false);data.SetPixels32(dataBytes);data.Apply(false);
        }
        public void OnArrival(int index,bool effect=true)
        {
            if(effect&&Skin!="shimmer")cellEffects[index]=Time.unscaledTime;
        }
        public void NotifyArrivals(IList<int> cells)
        {
            if (!dataDirty && cells.Count > 0)
            {
                foreach (int cell in cells)
                {
                    int index = TextureIndex(cell);
                    colorBytes[dataBytes.Length + index] = State.Board.Colors[cell];
                    dataBytes[index] = new Color32((byte)State.Board.Groups[cell], 0, 0, 255);
                }
                arrivalsDirty = true;
                QueueDataRefresh();
            }
            if(Skin=="shimmer")surface.AddCells(cells,true);
        }
        public float GroupComplete(int group)
        {
            GroupFeedbackVersion++;
            groupIndex=group;groupStarted=Time.unscaledTime;
            if(Skin=="shimmer")shimmerGroups.Enqueue(group);
            if(Skin=="gem")
            {
                var pixels=State.Board.Pixels[group];int step=pixels.Count<=12000?1:(pixels.Count+11999)/12000;
                foreach(int i in pixels){cellEffects.Remove(i);groupEffects.Remove(i);progressBytes[TextureIndex(i)]=new Color32(255,0,0,255);}
                for(int p=0;p<pixels.Count;p+=step)groupEffects[pixels[p]]=groupStarted;
            }
            return Skin=="gem"?.8f:Skin=="yarn"?.96f:.65f;
        }
        public float BeginSweep()
        {
            sweepActive=true;sweepStarted=Time.unscaledTime;completionSweepStarted=Math.Floor(Time.realtimeSinceStartupAsDouble*1000)/1000;sweepDuration=Skin=="yarn"?2:Skin=="gem"?1.527f:1.2f;
            if(Skin=="shimmer")shimmerSweepAt=surface.Clock;
            var cells=new List<int>();for(int i=0;i<State.Board.Groups.Length;i++)if(State.Board.Groups[i]>=0)cells.Add(i);
            cells.Sort((a,b)=>{var p=State.Board.Cell(a);var q=State.Board.Cell(b);int diagonal=(p.x+p.y).CompareTo(q.x+q.y);return diagonal!=0?diagonal:p.y!=q.y?p.y.CompareTo(q.y):p.x.CompareTo(q.x);});
            if(Skin=="gem"||Skin=="yarn")
            {
                ClearFillAnimation();
                if(Skin=="gem"&&cells.Count>12000){var sampled=new List<int>(12000);for(int i=0;i<12000;i++)sampled.Add(cells[(int)((long)i*(cells.Count-1)/11999)]);cells=sampled;}
                int maximum=int.MinValue;waveMin=int.MaxValue;
                foreach(int cell in cells){var p=State.Board.Cell(cell);waveMin=Math.Min(waveMin,p.x+p.y);maximum=Math.Max(maximum,p.x+p.y);}
                waveSpan=maximum-waveMin;
                if(Skin=="gem")
                {
                    completionCells=cells.ToArray();completionDelays=new float[completionCells.Length];
                    for(int i=0;i<completionCells.Length;i++){var p=State.Board.Cell(completionCells[i]);completionDelays[i]=(p.x+p.y-waveMin)*.9f/Mathf.Max(1,waveSpan);}
                }
            }
            return sweepDuration;
        }
        public void ClearFillAnimation()
        {
            cellEffects.Clear();groupEffects.Clear();for(int i=0;i<progressBytes.Length;i++)progressBytes[i]=new Color32(255,0,0,255);progress.SetPixels32(progressBytes);progress.Apply(false);
        }
        public void EndSweep()
        {
            sweepActive=false;ClearFillAnimation();if(Skin=="yarn")DisplayMaterial.SetFloat("yarn_wave_elapsed",-1);if(Skin=="shimmer"){DisplayMaterial.SetFloat("shimmer_wave",-1);DisplayMaterial.SetFloat("shimmer_wave_tail",0);}
        }
        public void OnCompletionHandoff(){surface?.Cancel();Preview=false;}
        public void SetCompletionPose(float zoom,Vector2 pan)
        {
            Zoom=zoomGoal=zoom;Pan=rawPan=pan;Moving=Rebounding=elastic=pinching=wheelZoom=false;zoomVelocity=0;afterMove=null;ApplyTransform();DisplayMaterial.SetFloat("scale",zoom);
            NotifyZoomButtonState();
        }
        void Update()
        {
            if(State==null||DisplayMaterial==null)return;
            float now=Time.unscaledTime;
            if(Skin=="shimmer")
            {
                if(!SurfacePaused&&(image.gameObject.activeInHierarchy||Preview))surface.Tick(Time.unscaledDeltaTime);
                if(shimmerGroup>=0&&(surface.Clock-shimmerGroupAt)/.65f>=1){shimmerGroups.Dequeue();shimmerGroup=-1;}
                if(!SurfacePaused&&shimmerGroup<0&&shimmerGroups.Count>0){shimmerGroup=shimmerGroups.Peek();shimmerGroupAt=surface.Clock;ShimmerGroupStarted?.Invoke(shimmerGroup);}
                DisplayMaterial.SetFloat("shimmer_group_index",shimmerGroup);
                DisplayMaterial.SetFloat("shimmer_group_strength",shimmerGroup<0?0:Mathf.Sin(Mathf.Clamp01((surface.Clock-shimmerGroupAt)/.65f)*Mathf.PI));
            }
            if(Moving)
            {
                float t=Mathf.Clamp01((now-moveStarted)/moveDuration);
                if(now-lastMoveRender>=moveRenderInterval||t>=1)
                {
                    float e=linearMove?t:hintEase?GlitterRules.HintEase(t):GlitterRules.Ease(t);
                    Zoom=logZoom?Mathf.Exp(Mathf.Lerp(Mathf.Log(fromZoom),Mathf.Log(toZoom),e)):Mathf.Lerp(fromZoom,toZoom,e);
                    Pan=resetZoomMotion?fromPan*fromZoom*(1-e)/Mathf.Max(Zoom,.0001f):Vector2.Lerp(fromPan,toPan,e);ApplyTransform();lastMoveRender=now;
                    if(t>=1)
                    {
                        Moving=false;
                        var callback=afterMove;
                        afterMove=null;
                        NotifyZoomButtonState();
                        callback?.Invoke();
                    }
                    else NotifyZoomButtonState();
                }
            }
            else
            {
                if(wheelZoom)
                {
                    Zoom=Mathf.SmoothDamp(Zoom,zoomGoal,ref zoomVelocity,.08f,float.PositiveInfinity,Time.unscaledDeltaTime);
                    Zoom=Mathf.Clamp(Zoom,.9f,MaxZoom);Pan=elastic?ElasticPan():ClampPan(Pan,Zoom);
                    if(Mathf.Abs(Zoom-zoomGoal)<.00001f){Zoom=zoomGoal;wheelZoom=false;}
                    NotifyZoomButtonState();
                }
                if(Rebounding)
                {
                    Pan=GlitterCameraMath.Rebound(reboundFrom,reboundTo,now-reboundAt);
                    if(now-reboundAt>=.12f){Pan=rawPan=reboundTo;Rebounding=false;}
                }
                ApplyTransform();
            }
            DisplayMaterial.SetFloat("scale",Preview?1:Zoom);
            DisplayMaterial.SetFloat("alpha_multiplier",GlitterCameraMath.BorderAlpha(Zoom,MaxZoom));
            DisplayMaterial.SetFloat("using_property_on",0);
            bool hint=HintTarget>=0&&State.CanFill(HintTarget)&&HintStarted>0;
            DisplayMaterial.SetFloat("hint_pulse_on",hint?1:0);
            if(hint)
            {
                float cycle=(now-HintStarted)%.8f;float strength=cycle<.5f?Mathf.Sin(cycle/.5f*Mathf.PI):0;
                var p=State.Board.Cell(HintTarget);DisplayMaterial.SetVector("flashing_pixel",new Vector4(p.x,p.y,0,0));
                DisplayMaterial.SetColor("flashing_color",hintPulseColor??State.Board.Colors[HintTarget]);DisplayMaterial.SetFloat("flashing_intensity",strength);
            }
            else DisplayMaterial.SetFloat("flashing_intensity",0);
            bool changed=false;remove.Clear();
            foreach(var pair in cellEffects)
            {
                float age=now-pair.Value;int ti=TextureIndex(pair.Key);
                byte frame=Skin=="yarn"?(byte)Mathf.Clamp(Mathf.RoundToInt(age/.48f*255),0,254):(byte)Mathf.Clamp((int)(age/.7f*25),0,24);
                if(age>=(Skin=="yarn"?.48f:.7f)){frame=255;remove.Add(pair.Key);}
                progressBytes[ti]=new Color32(frame,0,0,255);changed=true;
            }
            foreach(int i in remove)cellEffects.Remove(i);remove.Clear();
            foreach(var pair in groupEffects)
            {
                float age=now-pair.Value;byte frame=(byte)Mathf.Clamp((int)(age/.8f*30),0,29);
                if(age>=.8f){frame=255;remove.Add(pair.Key);}
                progressBytes[TextureIndex(pair.Key)]=new Color32(frame,128,0,255);changed=true;
            }
            foreach(int i in remove)groupEffects.Remove(i);
            if(Skin=="yarn")
            {
                bool active=now-groupStarted<.96f;DisplayMaterial.SetFloat("yarn_group_complete_index",active?groupIndex:-1);
                DisplayMaterial.SetFloat("yarn_group_complete_frame",active?Mathf.Clamp((int)((now-groupStarted)/.08f),0,11):-1);
            }
            float sweepAge=CompletionSweepElapsed;
            if(sweepActive&&sweepAge<sweepDuration)
            {
                float age=sweepAge;
                if(Skin=="yarn")
                {
                    DisplayMaterial.SetFloat("yarn_wave_elapsed",age);DisplayMaterial.SetFloat("yarn_wave_min_diagonal",waveMin);
                    DisplayMaterial.SetFloat("yarn_wave_interval",waveSpan>0?1.6f/waveSpan:0);DisplayMaterial.SetFloat("yarn_wave_duration",.4f);
                }
                else if(Skin=="gem")
                {
                    for(int i=0;i<completionCells.Length;i++)
                    {
                        float local=age-completionDelays[i];bool active=local>=0&&local<.594f;byte frame=active?(byte)Mathf.Clamp(Mathf.FloorToInt(local/.594f*24+.5f),0,24):(byte)255;
                        progressBytes[TextureIndex(completionCells[i])]=new Color32(frame,active?(byte)255:(byte)0,0,255);
                    }
                    changed=true;
                }
                else {DisplayMaterial.SetFloat("shimmer_wave",Mathf.Lerp(-.18f,1.18f,Mathf.Clamp01(age/.9f)));DisplayMaterial.SetFloat("shimmer_wave_tail",1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.9f,1.2f,age)));}
            }
            else if(Skin=="yarn")DisplayMaterial.SetFloat("yarn_wave_elapsed",-1);
            else if(Skin=="shimmer"){DisplayMaterial.SetFloat("shimmer_wave",-1);DisplayMaterial.SetFloat("shimmer_wave_tail",0);}
            if(changed){progress.SetPixels32(progressBytes);progress.Apply(false);}
        }
        public void ApplyTransform()
        {
            if(State==null)return;
            image.rectTransform.sizeDelta=new Vector2(State.Board.Width,State.Board.Height)*CellSize;
            image.rectTransform.anchoredPosition=new Vector2(-Pan.x,Pan.y)*CellSize;
        }
        public Vector2Int ScreenCell(Vector2 screen)
        {
            GlitterUICoordinates.ScreenPointToLocalPointInRectangle(image.rectTransform,screen,out var local);
            return new Vector2Int(Mathf.FloorToInt(local.x/CellSize+State.Board.Width*.5f),Mathf.FloorToInt(-local.y/CellSize+State.Board.Height*.5f));
        }
        public Vector2 ScreenCenter(int index)
        {
            var p=State.Board.Cell(index);var point=new Vector3((p.x+.5f-State.Board.Width*.5f)*CellSize,(State.Board.Height*.5f-p.y-.5f)*CellSize,0);
            return GlitterUICoordinates.WorldToScreenPoint(image.rectTransform,image.rectTransform.TransformPoint(point));
        }
        public Vector2 ClampPan(Vector2 value,float zoom)
        {
            var bounds=PanBounds(zoom);
            return new Vector2(Mathf.Clamp(value.x,bounds.x,bounds.z),Mathf.Clamp(value.y,bounds.y,bounds.w));
        }
        public Vector4 PanBounds(float zoom)
        {
            var b=State.Board;float z=Mathf.Max(BaseCell*zoom,.0001f);
            float minX=b.Bounds.xMin-b.Width*.5f+1.5f/z,maxX=b.Bounds.xMax-b.Width*.5f-1.5f/z;
            float minY=b.Bounds.yMin-b.Height*.5f+1.5f/z,maxY=b.Bounds.yMax-b.Height*.5f-1.5f/z;
            if(minX>maxX)minX=maxX=0;if(minY>maxY)minY=maxY=0;return new Vector4(minX,minY,maxX,maxY);
        }
        public void MoveTo(float zoom,Vector2 pan,float seconds,bool hint,Action done=null,bool logarithmic=false,bool linear=false,float renderInterval=0)
        {
            fromZoom=Zoom;toZoom=zoom;fromPan=Pan;toPan=ClampPan(pan,zoom);moveDuration=Mathf.Max(.001f,seconds);
            hintEase=hint;logZoom=logarithmic;linearMove=linear;moveRenderInterval=renderInterval;lastMoveRender=-1000;moveStarted=Time.unscaledTime;Moving=true;afterMove=done;
            zoomGoal=zoom;zoomVelocity=0;elastic=pinching=Rebounding=wheelZoom=false;resetZoomMotion=logarithmic&&pan==Vector2.zero&&zoom<=1.0001f;
            NotifyZoomButtonState();
        }
        public void CancelMove(){Moving=false;afterMove=null;zoomGoal=Zoom;wheelZoom=false;zoomVelocity=0;NotifyZoomButtonState();}
        public void SetTutorialView(){zoomGoal=Zoom;rawPan=Pan;ApplyTransform();NotifyZoomButtonState();}

        void NotifyZoomButtonState()
        {
            bool reset = ShouldResetZoom;
            if(shouldResetZoom == reset)return;
            shouldResetZoom = reset;
            ZoomButtonStateChanged?.Invoke(reset);
        }
        internal void StartHintPulse(int target, Color32 color)
        {
            HintTarget = target;
            HintStarted = Time.unscaledTime;
            hintPulseColor = color;
        }

        public void ClearHint()
        {
            hintPulseColor = null;
            HintTarget=-1;HintStarted=0;if(DisplayMaterial==null)return;DisplayMaterial.SetFloat("hint_pulse_on",0);DisplayMaterial.SetVector("flashing_pixel",new Vector4(-1,-1,0,0));DisplayMaterial.SetFloat("flashing_intensity",0);
        }
        public void BeginPan()
        {Rebounding=false;elastic=true;rawPan=Pan;}
        public void EndPan()
        {
            elastic=pinching=false;var target=ClampPan(Pan,Zoom);
            if(Vector2.Distance(Pan,target)*CellSize<=.75f){Pan=rawPan=target;Rebounding=false;return;}
            reboundFrom=Pan;reboundTo=target;reboundAt=Time.unscaledTime;Rebounding=true;
        }
        Vector2 ElasticPan()
        {
            if(pinching)return rawPan;
            return GlitterCameraMath.Elastic(rawPan,PanBounds(Zoom),viewport.rect.size*.18f/Mathf.Max(CellSize,.0001f));
        }
        public void Drag(Vector2 designDelta)
        {
            if(!elastic)BeginPan();rawPan+=new Vector2(-designDelta.x,designDelta.y)/Mathf.Max(CellSize,.0001f);Pan=ElasticPan();ApplyTransform();
        }
        public void Pinch(float ratio,Vector2 screen,Vector2 designDelta)
        {
            if(!elastic)BeginPan();pinching=true;GlitterUICoordinates.ScreenPointToLocalPointInRectangle(viewport,screen,out var focal);
            float target=Mathf.Clamp(Zoom*ratio,.9f,MaxZoom);var offset=new Vector2(focal.x,-focal.y);
            rawPan+=offset/(BaseCell*Zoom)-offset/(BaseCell*target)-new Vector2(designDelta.x,-designDelta.y)/(BaseCell*target);
            Zoom=zoomGoal=target;wheelZoom=false;zoomVelocity=0;Pan=ElasticPan();ApplyTransform();
            NotifyZoomButtonState();
        }
        public void RequestWheelZoom(float ratio)
        {if(ratio<=0)return;zoomGoal=Mathf.Clamp(zoomGoal*ratio,.9f,MaxZoom);wheelZoom=true;elastic=pinching=Rebounding=false;}
        void Release()
        {
            CancelDataRefresh();dataDirty=arrivalsDirty=false;
            surface?.Cancel();
            foreach(var tex in new[]{colors,data,progress,stars})if(tex!=null)Destroy(tex);
            colors=data=progress=stars=null;cellEffects.Clear();groupEffects.Clear();surface=null;shimmerGroups.Clear();
        }
        void OnDestroy(){Release();if(DisplayMaterial!=null)Destroy(DisplayMaterial);}
    }
}
