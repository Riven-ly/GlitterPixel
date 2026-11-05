Shader "GlitterPixel/ParticlesAdditive"
{
    Properties
    {
        [PerRendererData] _MainTex("Texture",2D)="white"{}
        _StencilComp("Stencil Comparison",Float)=8
        _Stencil("Stencil ID",Float)=0
        _StencilOp("Stencil Operation",Float)=0
        _StencilWriteMask("Stencil Write Mask",Float)=255
        _StencilReadMask("Stencil Read Mask",Float)=255
        _ColorMask("Color Mask",Float)=15
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha One ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct vertex {float4 pos:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            struct fragment {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;float4 world:TEXCOORD1;};
            sampler2D _MainTex;
            float4 _ClipRect;
            fragment vert(vertex v){fragment o;o.world=v.pos;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;return o;}
            fixed4 frag(fragment i):SV_Target
            {
                fixed4 result=tex2D(_MainTex,i.uv)*i.color;
                #ifdef UNITY_UI_CLIP_RECT
                result.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
