using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    // A circular stroke of the source font at the original pixel radius.
    public sealed class GlitterTextOutline : BaseMeshEffect
    {
        public Color stroke=Color.white;
        public float radius=6;
        readonly List<UIVertex> original=new List<UIVertex>();
        readonly List<UIVertex> mesh=new List<UIVertex>();
        public override void ModifyMesh(VertexHelper helper)
        {
            if(!IsActive())return;original.Clear();helper.GetUIVertexStream(original);mesh.Clear();
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI*2/16;var offset=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius;
                foreach(var v in original){var p=v;p.position+=offset;var tint=stroke;tint.a*=v.color.a/255f;p.color=tint;mesh.Add(p);}
            }
            mesh.AddRange(original);helper.Clear();helper.AddUIVertexTriangleStream(mesh);
        }
    }
}
