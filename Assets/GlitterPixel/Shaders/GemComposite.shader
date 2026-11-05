Shader "GlitterPixel/GemComposite"
{
    Properties
    {
        [PerRendererData] _MainTex("UI Texture",2D)="white"{}
        base_tex("Original body",2D)="white"{}
        highlight_tex("Original facets",2D)="white"{}
        gem_color("Gem color",Color)=(1,1,1,1)
        _UseVertexColor("Use per-flight vertex color",Float)=0
        _StencilComp("Stencil Comparison",Float)=8
        _Stencil("Stencil ID",Float)=0
        _StencilOp("Stencil Operation",Float)=0
        _StencilWriteMask("Stencil Write Mask",Float)=255
        _StencilReadMask("Stencil Read Mask",Float)=255
        _ColorMask("Color Mask",Float)=15
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct vertex {float4 pos:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            struct fragment {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;float4 world:TEXCOORD1;};
            sampler2D base_tex,highlight_tex;
            float4 gem_color,_ClipRect;
            float _UseVertexColor;
            fragment vert(vertex v){fragment o;o.world=v.pos;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;return o;}
            float3 to_srgb(float3 c)
            {c=saturate(c);return lerp(1.055*pow(c,1.0/2.4)-.055,c*12.92,step(c,.0031308));}
            float3 to_linear(float3 c)
            {c=saturate(c);return lerp(pow((c+.055)/1.055,2.4),c/12.92,step(c,.04045));}
            float4 frag(fragment i):SV_Target
            {
                float4 gem=_UseVertexColor>.5?i.color:gem_color;
                float4 tint=_UseVertexColor>.5?float4(1,1,1,1):i.color;
                float4 body=tex2D(base_tex,i.uv),facet=tex2D(highlight_tex,i.uv);
                float value=max(gem.r,max(gem.g,gem.b));
                if(value<.28)
                {
                    float dark=1-smoothstep(.12,.28,value);
                    float face=smoothstep(.25,.75,dot(facet.rgb,float3(.299,.587,.114)));
                    facet.a=min(1,facet.a*(1+.30*dark*face));
                }
                float3 body_rgb=to_srgb(body.rgb)*to_srgb(gem.rgb),facet_rgb=to_srgb(facet.rgb);
                float body_alpha=body.a*gem.a;
                float alpha=facet.a+body_alpha*(1-facet.a);
                float3 premultiplied=facet_rgb*facet.a+body_rgb*body_alpha*(1-facet.a);
                float3 combined=alpha>.0001?premultiplied/alpha:float3(0,0,0);
                float4 result=float4(to_linear(combined),alpha)*tint;
                #ifdef UNITY_UI_CLIP_RECT
                result.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
