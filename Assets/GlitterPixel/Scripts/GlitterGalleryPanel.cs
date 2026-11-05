using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    // Uniform-border/corner subset of Godot 4.7 StyleBoxFlat::draw (no skew).
    // Gallery title and original default scrollbar; MIT: ThirdPartyNotices/Godot.txt.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterGalleryPanel : MaskableGraphic
    {
        public GlitterApp app;
        public float radius=16,borderWidth=4,shadowSize=2;
        public int cornerDetail=8;
        public Vector2 shadowOffset=new Vector2(0,2);
        public Color borderColor=new Color32(216,190,245,255),shadowColor=new Color(.42f,.25f,.58f,.24f);
        Vector2 Point(int corner,int detail,float growth,float styleGrowth,float r,Vector2 offset)
        {
            var size=rectTransform.rect.size;float centerRadius=r-styleGrowth;
            var center=corner==0?new Vector2(centerRadius,centerRadius):corner==1?new Vector2(size.x-centerRadius,centerRadius):corner==2?new Vector2(size.x-centerRadius,size.y-centerRadius):new Vector2(centerRadius,size.y-centerRadius);
            float angle=(float)((corner+detail/(double)cornerDetail)*(Math.PI*.5)+Math.PI);
            var p=center+new Vector2(MathF.Cos(angle),MathF.Sin(angle))*Mathf.Max(0,r+growth-styleGrowth)+offset;
            return new Vector2(rectTransform.rect.xMin+p.x,rectTransform.rect.yMax-p.y);
        }
        void Rounded(VertexHelper vh,float inner,float outer,float style,Color inside,Color outside,bool filled,float r,Vector2 offset)
        {
            int start=vh.currentVertCount,points=(cornerDetail+1)*4;
            for(int corner=0;corner<4;corner++)for(int detail=0;detail<=cornerDetail;detail++)
            {vh.AddVert(Point(corner,detail,inner,style,r,offset),inside,Vector2.zero);if(!filled)vh.AddVert(Point(corner,detail,outer,style,r,offset),outside,Vector2.zero);}
            if(filled){int last=points-1;for(int i=0;i<points/2-1;i++){vh.AddTriangle(start+i,start+last-i-1,start+i+1);vh.AddTriangle(start+i,start+last-i,start+last-i-1);}}
            else for(int i=0;i<points*2;i++)vh.AddTriangle(start+i,start+(i+2)%(points*2),start+(i+1)%(points*2));
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();float r=Mathf.Min(radius,Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.5f),aa=1/app.canvas.scaleFactor;
            if(shadowSize>0)
            {
                var clear=shadowColor;clear.a=0;Rounded(vh,0,shadowSize,0,shadowColor,clear,false,r,shadowOffset);Rounded(vh,0,0,0,shadowColor,shadowColor,true,r,shadowOffset);
            }
            if(borderWidth<=0)
            {
                var clear=color;clear.a=0;Rounded(vh,-aa*.5f,-aa*.5f,0,color,color,true,r,Vector2.zero);Rounded(vh,-aa*.5f,aa*.5f,0,color,clear,false,r,Vector2.zero);return;
            }
            float inner=-borderWidth,style=-aa;var transparentBorder=borderColor;transparentBorder.a=0;
            Rounded(vh,inner,inner,style,color,color,true,r,Vector2.zero);
            Rounded(vh,inner+aa*.5f,-aa*.5f,style,borderColor,borderColor,false,r,Vector2.zero);
            Rounded(vh,inner-aa*.5f,inner+aa*.5f,style,color,borderColor,false,r,Vector2.zero);
            Rounded(vh,-aa*.5f,aa*.5f,style,borderColor,transparentBorder,false,r,Vector2.zero);
        }
    }
}
