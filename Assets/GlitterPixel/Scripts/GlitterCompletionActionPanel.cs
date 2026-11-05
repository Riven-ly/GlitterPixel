using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    // Uniform-corner, border-free subset of Godot4.7 StyleBoxFlat::draw.
    // MIT: ThirdPartyNotices/Godot.txt. Saved as a static UGUI component.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterCompletionActionPanel : MaskableGraphic
    {
        public GlitterApp app;
        public float radius=24,shadowSize=5,antiAliasSize=1;
        public int cornerDetail=8;
        public Color shadowColor=new Color(.18f,.11f,.25f,.22f);
        Vector2 Point(int corner,int detail,float growth,float r)
        {
            var size=rectTransform.rect.size;Vector2 center=corner==0?new Vector2(r,r):corner==1?new Vector2(size.x-r,r):corner==2?new Vector2(size.x-r,size.y-r):new Vector2(r,size.y-r);float angle=(float)((corner+detail/(double)cornerDetail)*(Math.PI*.5)+Math.PI);var p=center+new Vector2(MathF.Cos(angle),MathF.Sin(angle))*(r+growth);return new Vector2(rectTransform.rect.xMin+p.x,rectTransform.rect.yMax-p.y);
        }
        void Rounded(VertexHelper vh,float inner,float outer,Color inside,Color outside,bool filled,float r)
        {
            int start=vh.currentVertCount,points=(cornerDetail+1)*4;
            for(int corner=0;corner<4;corner++)for(int detail=0;detail<=cornerDetail;detail++){vh.AddVert(Point(corner,detail,inner,r),inside,Vector2.zero);if(!filled)vh.AddVert(Point(corner,detail,outer,r),outside,Vector2.zero);}
            if(filled){int last=points-1;for(int i=0;i<points/2-1;i++){vh.AddTriangle(start+i,start+last-i-1,start+i+1);vh.AddTriangle(start+i,start+last-i,start+last-i-1);}}
            else for(int i=0;i<points*2;i++)vh.AddTriangle(start+i,start+(i+2)%(points*2),start+(i+1)%(points*2));
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();float r=Mathf.Min(radius,Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.5f);var transparentShadow=shadowColor;transparentShadow.a=0;Rounded(vh,0,shadowSize,shadowColor,transparentShadow,false,r);Rounded(vh,0,0,shadowColor,shadowColor,true,r);
            float aa=antiAliasSize/app.canvas.scaleFactor;Rounded(vh,-aa*.5f,-aa*.5f,color,color,true,r);var transparent=color;transparent.a=0;Rounded(vh,-aa*.5f,aa*.5f,color,transparent,false,r);
        }
    }
}
