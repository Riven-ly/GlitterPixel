using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlitterGuideMask : MaskableGraphic
    {
        public Material template;
        Material instance;
        protected override void OnEnable(){base.OnEnable();if(template!=null){instance=new Material(template);material=instance;}}
        public void SetHole(Rect hole, bool circular = false)
        {
            if(instance==null)return;
            Vector2 size = rectTransform.rect.size;
            Vector2 center = hole.center;
            float diameter = Mathf.Min(hole.width, hole.height);
            float cornerRadius = diameter * (circular ? .5f : .16f);
            Vector2 halfSize = circular ? Vector2.one * cornerRadius : hole.size * .5f;
            instance.SetVector("mask_size", new Vector4(size.x, size.y, 0, 0));
            instance.SetVector("focus_center", new Vector4(center.x, center.y, 0, 0));
            instance.SetVector("focus_half_size", new Vector4(halfSize.x, halfSize.y, 0, 0));
            instance.SetFloat("corner_radius", cornerRadius);
        }
        protected override void OnDisable(){base.OnDisable();Destroy(instance);instance=null;material=null;}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            vh.AddVert(new Vector2(r.xMin,r.yMin),color,new Vector2(0,1));vh.AddVert(new Vector2(r.xMin,r.yMax),color,new Vector2(0,0));
            vh.AddVert(new Vector2(r.xMax,r.yMax),color,new Vector2(1,0));vh.AddVert(new Vector2(r.xMax,r.yMin),color,new Vector2(1,1));
            vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
        }
    }
}
