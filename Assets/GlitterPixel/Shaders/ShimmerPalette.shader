Shader "GlitterPixel/ShimmerPalette" {
Properties {
[PerRendererData] _MainTex("UI Texture", 2D) = "white" {}
_StencilComp("Stencil Comparison",Float)=8
_Stencil("Stencil ID",Float)=0
_StencilOp("Stencil Operation",Float)=0
_StencilWriteMask("Stencil Write Mask",Float)=255
_StencilReadMask("Stencil Read Mask",Float)=255
_ColorMask("Color Mask",Float)=15
liquid_base_tex("liquid_base_tex",2D)="white" {}
liquid_detail_tex("liquid_detail_tex",2D)="white" {}
palette_color("palette_color",Vector)=(1.0,1.0,1.0,1.0)
selection_ring("selection_ring",Float)=0
}
SubShader {

Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.5
#pragma multi_compile_local _ UNITY_UI_CLIP_RECT
#include "UnityCG.cginc"
#include "UnityUI.cginc"
struct appdata { float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR; };
struct v2f { float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;float4 world:TEXCOORD1;float4 screen:TEXCOORD2; };
float4 _ClipRect;
v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;o.screen=ComputeScreenPos(o.vertex);return o;}

sampler2D liquid_base_tex;
sampler2D liquid_detail_tex;
float4 palette_color;
bool selection_ring;

float2 V2(float x){return float2(x,x);} float2 V2(float2 x){return x;}
float3 V3(float x){return float3(x,x,x);} float3 V3(float3 x){return x;}
float4 V4(float x){return float4(x,x,x,x);} float4 V4(float4 x){return x;}
float mod(float a,float b){return a-b*floor(a/b);}
float2 mod(float2 a,float2 b){return a-b*floor(a/b);}
float2 mod(float2 a,float b){return a-b*floor(a/b);}
#define lessThan(a,b) ((a)<(b))
#define lessThanEqual(a,b) ((a)<=(b))
#define greaterThan(a,b) ((a)>(b))
#define greaterThanEqual(a,b) ((a)>=(b))
#define CURRENT_RENDERER 0
#define RENDERER_COMPATIBILITY 0
#define TIME _Time.y
static float2 UV; static float2 SCREEN_UV; static float4 COLOR;
float4 SourceLod(sampler2D t,float2 uv,float lod){float4 c=tex2Dlod(t,float4(uv.x,1-uv.y,0,lod));return c;}
float4 SourceGrad(sampler2D t,float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(t,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}

float4 S_liquid_base_tex(float2 uv){float4 c=tex2D(liquid_base_tex,float2(uv.x,1-uv.y));return c;}
float4 L_liquid_base_tex(float2 uv,float lod){float4 c=tex2Dlod(liquid_base_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_liquid_base_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(liquid_base_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_liquid_detail_tex(float2 uv){float4 c=tex2D(liquid_detail_tex,float2(uv.x,1-uv.y));return c;}
float4 L_liquid_detail_tex(float2 uv,float lod){float4 c=tex2Dlod(liquid_detail_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_liquid_detail_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(liquid_detail_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}





float4 shimmer_liquid(float2 uv,float4 tint,float tail,float settle) {
	float2 p=(uv-V2(.5))*2.0;
	float spread=smoothstep(0.0,.85,settle);
	float2 q=p;
	q.x/=1.0-.32*tail*(1.0-smoothstep(-.85,.4,q.y));
	float2 art_uv=q*.5+.5;
	float inside=step(0.0,art_uv.x)*step(art_uv.x,1.0)*step(0.0,art_uv.y)*step(art_uv.y,1.0);
	float4 base=S_liquid_base_tex(clamp(art_uv,V2(0.0),V2(1.0)));
	float4 detail=S_liquid_detail_tex(clamp(art_uv,V2(0.0),V2(1.0)));
	float3 body=lerp(tint.rgb,detail.rgb,detail.a);
	float exponent=lerp(2.0,14.0,spread);
	float metric=pow(pow(abs(p.x),exponent)+pow(abs(p.y),exponent),1.0/exponent);
	float aa=max(fwidth(metric),.002);
	float flat_coverage=1.0-smoothstep(1.0-aa,1.0+aa,metric);
	float coverage=lerp(base.a*inside,flat_coverage,spread);
	return float4(lerp(body,tint.rgb,spread),coverage*tint.a*(1.0-smoothstep(.55,1.0,settle)));
}



void GodotFragment() {
	float r = length(UV - V2(.5));
	float aa = max(fwidth(r), .001);
	float alpha = 1.0 - smoothstep(.475-aa, .475+aa, r);
	float3 color = palette_color.rgb;
	if (selection_ring) {
		alpha *= smoothstep(.449-aa, .449+aa, r);
	} else {
		float4 bead = shimmer_liquid(UV, palette_color, 0.0, 0.0);
		
		float2 shadow_uv = (UV - float2(.5, .83)) / float2(.34, .075);
		float shadow = exp(-dot(shadow_uv, shadow_uv) * 2.0) * .15;
		float combined = bead.a + shadow * (1.0 - bead.a);
		COLOR = float4((bead.rgb * bead.a + float3(.15, .10, .20) * shadow * (1.0 - bead.a)) / max(combined, .0001), combined);
	}
	if (selection_ring) {
		COLOR = float4(color, alpha * palette_color.a);
	}
}


float4 frag(v2f i):SV_Target{UV=float2(i.uv.x,1-i.uv.y);SCREEN_UV=i.screen.xy/i.screen.w;SCREEN_UV.y=1-SCREEN_UV.y;COLOR=1;GodotFragment();COLOR*=i.color;
#ifdef UNITY_UI_CLIP_RECT
COLOR.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
#endif
return COLOR;}
ENDCG
}

}
}
