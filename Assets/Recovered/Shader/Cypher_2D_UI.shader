// Reconstructed from the same-build GLES programs and serialized pass state.
// Evidence: Reconstruction/Fidelity/ui-particles/original-ui-gles-{0,1}.txt
// and original-ui-shader-state.json, sharedassets1.assets pathID 287.
Shader "Cypher/2D/UI" {
	Properties {
		[PerRendererData] _MainTex ("Main Texture", 2D) = "white" {}
		[HDR] _Color ("Tint", Vector) = (1,1,1,1)
		_Premultiply ("Premultiply (1 = 2D/Default look, 0 = 2D/Unlit look)", Float) = 1
		_AlphaMultiplier ("Alpha Multiplier", Range(0, 32)) = 1
		_PMAAlphaBlend ("PMA Alpha Blend", Float) = 1
		[Enum(UnityEngine.Rendering.BlendMode)] _BlendSrc ("Blend Src", Float) = 1
		[Enum(UnityEngine.Rendering.BlendMode)] _BlendDst ("Blend Dst", Float) = 10
		[Enum(UnityEngine.Rendering.BlendOp)] _BlendOp ("Blend Operation", Float) = 0
		[Enum(UnityEngine.Rendering.CullMode)] _CullV2 ("Cull Mode", Float) = 0
		_StencilComp ("Stencil Comparison", Float) = 8
		_Stencil ("Stencil ID", Float) = 0
		_StencilOp ("Stencil Operation", Float) = 0
		_StencilWriteMask ("Stencil Write Mask", Float) = 255
		_StencilReadMask ("Stencil Read Mask", Float) = 255
		_ColorMask ("Color Mask", Float) = 15
		_ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)
		[Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
	}
	
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull [_CullV2] Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend [_BlendSrc] [_BlendDst]
        BlendOp [_BlendOp]
        ColorMask [_ColorMask]
        Pass { Name "Default" CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
        #include "UnityCG.cginc"
        struct input { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
        struct output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; float4 local:TEXCOORD1; };
        sampler2D _MainTex; float4 _MainTex_ST; half4 _Color; float4 _ClipRect;
        half _AlphaMultiplier; half _Premultiply; half _PMAAlphaBlend;
        output vert(input v) {
            output o;
            o.local=v.vertex;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.uv=TRANSFORM_TEX(v.uv,_MainTex);
            o.color=v.color*_Color;
            o.color.a*=_AlphaMultiplier;
            return o;
        }
        half4 frag(output i):SV_Target {
            half4 c=tex2D(_MainTex,i.uv)*i.color;
            // Original GLSL: rgb *= 1 + Premultiply * (alpha - 1).
            // Alpha uses a separate PMAAlphaBlend factor, without saturation.
            c.rgb*=1.0h+_Premultiply*(c.a-1.0h);
            c.a*=1.0h+_Premultiply*(_PMAAlphaBlend-1.0h);
            // Both original variants always clip every channel, including RGB
            // for additive rendering. No UNITY_UI_CLIP_RECT keyword is present.
            float2 inside=step(_ClipRect.xy,i.local.xy)*step(i.local.xy,_ClipRect.zw);
            c*=inside.x*inside.y;
            #ifdef UNITY_UI_ALPHACLIP
            clip(c.a-0.001);
            #endif
            return c;
        }
        ENDCG }
    }
}
