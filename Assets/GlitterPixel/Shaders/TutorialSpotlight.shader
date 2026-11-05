Shader "GlitterPixel/TutorialSpotlight"
{
    Properties
    {
        mask_size("Mask size",Vector)=(1080,1920,0,0)
        focus_center("Focus center",Vector)=(540,960,0,0)
        focus_half_size("Focus half size",Vector)=(64,64,0,0)
        corner_radius("Corner radius",Float)=20
        feather("Feather",Float)=6
        darkness("Darkness",Float)=.52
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
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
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
            float2 mask_size,focus_center,focus_half_size;float corner_radius,feather,darkness;float4 _ClipRect;
            fragment vert(vertex v){fragment o;o.world=v.pos;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;return o;}
            fixed4 frag(fragment i):SV_Target
            {
                float2 edge=abs(i.uv*mask_size-focus_center)-(focus_half_size-corner_radius);
                float distance=length(max(edge,0))+min(max(edge.x,edge.y),0)-corner_radius;
                fixed4 result=fixed4(0,0,0,smoothstep(0,feather,distance)*darkness*i.color.a);
                #ifdef UNITY_UI_CLIP_RECT
                result.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
