using System;
using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    // Same candidate selection, 50 ms star steps and 16 landing uniforms as sparkle_surface.gd.
    public sealed class GlitterShimmerSurface
    {
        sealed class Star {public int index;public float size;public bool growing=true;}
        struct Landing {public Vector2 center;public float started;public bool active;}
        readonly GlitterBoard board;
        readonly Texture2D texture;
        readonly Material material;
        readonly Color32[] pixels;
        readonly bool[] seen;
        readonly Vector4[] profiles;
        readonly List<int> available=new List<int>();
        readonly List<Star> active=new List<Star>();
        readonly Landing[] landing=new Landing[16];
        readonly Vector4[] uniforms=new Vector4[16];
        readonly System.Random rng=new System.Random();
        readonly int noiseOffset;
        int candidates,eligible,landingSlot=12;
        float starUpdated=-1,noiseUpdated=-1;
        bool first=true;
        public float Clock {get;private set;}
        bool stopped;
        public GlitterShimmerSurface(GlitterState state,Texture2D target,Material display):this(state.Board,state.Order,target,display){}
        public GlitterShimmerSurface(GlitterBoard source,IList<int> cells,Texture2D target,Material display)
        {
            board=source;texture=target;material=display;int count=board.Width*board.Height;
            pixels=new Color32[count];seen=new bool[count];profiles=new Vector4[count];noiseOffset=rng.Next(100000);
            material.SetFloat("shimmer_star_states_enabled",1);material.SetTexture("shimmer_star_states",texture);
            texture.SetPixels32(pixels);texture.Apply(false);AddCells(cells,false);Upload();
        }
        public void ClearCells()
        {
            candidates=eligible=0;available.Clear();active.Clear();starUpdated=-1;first=true;Array.Clear(seen,0,seen.Length);Array.Clear(landing,0,landing.Length);Array.Clear(pixels,0,pixels.Length);texture.SetPixels32(pixels);texture.Apply(false);Upload();
        }
        public void Cancel(){if(stopped)return;stopped=true;active.Clear();Array.Clear(landing,0,landing.Length);material.SetFloat("shimmer_star_states_enabled",0);Upload();}
        int TextureIndex(int index)=>(board.Height-1-index/board.Width)*board.Width+index%board.Width;
        float Random(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        public void AddCells(IList<int> cells,bool arriving)
        {
            var added=new List<int>();foreach(int i in cells)if(!seen[i]){seen[i]=true;candidates++;added.Add(i);}
            int add=Math.Min(added.Count,(int)Math.Floor(candidates*.6)-eligible);
            for(int i=0;i<add;i++)
            {
                int pick=rng.Next(i,added.Count),index=added[pick];added[pick]=added[i];added[i]=index;
                float maximum=Random(.64f,1.6f);profiles[index]=new Vector4(Random(0,1),Random(0,1),maximum,Random(0,1)*maximum);available.Add(index);eligible++;
            }
            if(arriving&&cells.Count>0)
            {
                var p=board.Cell(cells[cells.Count/2]);landing[landingSlot]=new Landing{center=new Vector2(p.x+.5f,p.y+.5f),started=Clock,active=true};landingSlot=12+(landingSlot-12+1)%4;
            }
        }
        public void Tick(float delta)
        {
            if(stopped||candidates==0)return;Clock+=Mathf.Min(delta,.1f);
            if(starUpdated<0||Clock-starUpdated>=.05f)Step();Upload();
        }
        void Pixel(int i,float size)
        {
            var p=profiles[i];pixels[TextureIndex(i)]=new Color32((byte)Mathf.RoundToInt(p.x*255),(byte)Mathf.RoundToInt(p.y*255),(byte)Mathf.RoundToInt(size/p.z*255),255);
        }
        void Step()
        {
            starUpdated=Clock;bool changed=active.Count>0;var survivors=new List<Star>();
            foreach(var star in active)
            {
                star.size+=star.growing?.12f:-.12f;
                if(star.size>=profiles[star.index].z){star.size=profiles[star.index].z;star.growing=false;}
                if(star.size<=0){available.Add(star.index);pixels[TextureIndex(star.index)]=new Color32();}
                else {survivors.Add(star);Pixel(star.index,star.size);}
            }
            active.Clear();active.AddRange(survivors);int limit=Mathf.FloorToInt(eligible*.13f);
            while(active.Count<limit&&available.Count>0)
            {
                int pick=rng.Next(available.Count),index=available[pick];available[pick]=available[available.Count-1];available.RemoveAt(available.Count-1);
                float size=first?profiles[index].w:0;active.Add(new Star{index=index,size=size});Pixel(index,size);changed=true;
            }
            if(changed){first=false;texture.SetPixels32(pixels);texture.Apply(false);}
        }
        void Upload()
        {
            Array.Clear(uniforms,0,uniforms.Length);
            for(int i=0;i<landing.Length;i++)if(landing[i].active)
            {
                float phase=Mathf.Clamp01((Clock-landing[i].started)/.16f);if(phase>=1){landing[i].active=false;continue;}
                float envelope=Mathf.Sin(phase*Mathf.PI);uniforms[i]=new Vector4(landing[i].center.x,landing[i].center.y,1.05f*(.35f+.65f*envelope),envelope);
            }
            if(noiseUpdated<0||Clock-noiseUpdated>.04f){noiseUpdated=Clock;material.SetFloat("shimmer_time",((noiseOffset+(int)(Clock*1000))%100000)/1000f);}
            material.SetVectorArray("shimmer_stars",uniforms);
        }
    }
}
