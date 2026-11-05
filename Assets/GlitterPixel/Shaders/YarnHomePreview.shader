Shader "GlitterPixel/YarnHomePreview" {
Properties {
[PerRendererData] _MainTex("UI Texture", 2D) = "white" {}
_StencilComp("Stencil Comparison",Float)=8
_Stencil("Stencil ID",Float)=0
_StencilOp("Stencil Operation",Float)=0
_StencilWriteMask("Stencil Write Mask",Float)=255
_StencilReadMask("Stencil Read Mask",Float)=255
_ColorMask("Color Mask",Float)=15
_SrcBlend("Source blend",Float)=5
_DstBlend("Destination blend",Float)=10
progress_tex("progress_tex",2D)="white" {}
colored_mask_tex("colored_mask_tex",2D)="white" {}
knit_style_tex("knit_style_tex",2D)="white" {}
knit_style_dark_tex("knit_style_dark_tex",2D)="white" {}
knit_highlight_tex("knit_highlight_tex",2D)="white" {}
board_size("board_size",Vector)=(1.0,1.0,0,0)
}
SubShader {

Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend [_SrcBlend] [_DstBlend] ColorMask [_ColorMask]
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

sampler2D progress_tex;
sampler2D colored_mask_tex;
sampler2D knit_style_tex;
sampler2D knit_style_dark_tex;
sampler2D knit_highlight_tex;
float2 board_size;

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

float4 S_progress_tex(float2 uv){float4 c=tex2D(progress_tex,float2(uv.x,1-uv.y));return c;}
float4 L_progress_tex(float2 uv,float lod){float4 c=tex2Dlod(progress_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_progress_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(progress_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_colored_mask_tex(float2 uv){float4 c=tex2D(colored_mask_tex,float2(uv.x,1-uv.y));return c;}
float4 L_colored_mask_tex(float2 uv,float lod){float4 c=tex2Dlod(colored_mask_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_colored_mask_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(colored_mask_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_knit_style_tex(float2 uv){float4 c=tex2D(knit_style_tex,float2(uv.x,1-uv.y));return c;}
float4 L_knit_style_tex(float2 uv,float lod){float4 c=tex2Dlod(knit_style_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_knit_style_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(knit_style_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_knit_style_dark_tex(float2 uv){float4 c=tex2D(knit_style_dark_tex,float2(uv.x,1-uv.y));return c;}
float4 L_knit_style_dark_tex(float2 uv,float lod){float4 c=tex2Dlod(knit_style_dark_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_knit_style_dark_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(knit_style_dark_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_knit_highlight_tex(float2 uv){float4 c=tex2D(knit_highlight_tex,float2(uv.x,1-uv.y));return c;}
float4 L_knit_highlight_tex(float2 uv,float lod){float4 c=tex2Dlod(knit_highlight_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_knit_highlight_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(knit_highlight_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}






float3 yarn_color_to_srgb(float3 color) {
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	return color;
#else
	float3 c = clamp(color, 0.0, 1.0);
	float3 low = c * 12.92;
	float3 high = 1.055 * pow(c, V3(1.0 / 2.4)) - V3(0.055);
	return lerp(high, low, lessThanEqual(c, V3(0.0031308)));
#endif
}

float3 yarn_srgb_to_output(float3 color) {
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	return color;
#else
	float3 c = clamp(color, 0.0, 1.0);
	float3 low = c / 12.92;
	float3 high = pow((c + V3(0.055)) / 1.055, V3(2.4));
	return lerp(high, low, lessThanEqual(c, V3(0.04045)));
#endif
}












float4 sample_yarn_final(sampler2D atlas, float2 pixel_fraction,
		float2 cell_dx, float2 cell_dy) {
	float2 f = clamp(pixel_fraction, V2(0.005), V2(0.995));
	float2 atlas_uv = float2(f.x, (11.0 + f.y) / 12.0);
	float2 atlas_dx = float2(cell_dx.x, cell_dx.y / 12.0);
	float2 atlas_dy = float2(cell_dy.x, cell_dy.y / 12.0);
	return SourceGrad(atlas, atlas_uv, atlas_dx, atlas_dy);
}


float4 apply_yarn_style(float4 original_color, float2 pixel_fraction,
		float2 cell_dx, float2 cell_dy) {
	float3 original_srgb = yarn_color_to_srgb(original_color.rgb);
	float luminance = dot(original_srgb, float3(0.299, 0.587, 0.114));
	bool dark_yarn = luminance < 0.20;
	float4 yarn_sample = dark_yarn
		? sample_yarn_final(knit_style_dark_tex, pixel_fraction, cell_dx, cell_dy)
		: sample_yarn_final(knit_style_tex, pixel_fraction, cell_dx, cell_dy);
	float3 tint_color = dark_yarn ? min(original_srgb * 1.1, V3(1.0)) : original_srgb;
	float3 tinted = tint_color * yarn_color_to_srgb(yarn_sample.rgb);
	
	float3 backed_tint = lerp(original_srgb * 0.8, tinted,
		clamp(yarn_sample.a, 0.0, 1.0));
	float4 highlight = G_knit_highlight_tex(
		clamp(pixel_fraction, V2(0.02), V2(0.98)), cell_dx, cell_dy);
	float strength = dark_yarn ? 0.20 : 0.10;
	float3 final_srgb = lerp(backed_tint, yarn_color_to_srgb(highlight.rgb),
		highlight.a * strength);
	return float4(yarn_srgb_to_output(final_srgb), original_color.a);
}


void GodotFragment() {
	float2 pixel_coord = UV * board_size;
	
	float2 cell_dx = ddx(pixel_coord);
	float2 cell_dy = ddy(pixel_coord);
	float2 cell_coord = clamp(floor(pixel_coord), V2(0.0), board_size - V2(1.0));
	float2 cell_uv = (cell_coord + V2(0.5)) / board_size;
	float4 base_color = S_progress_tex( cell_uv);

	if (base_color.a <= 0.001) {
		COLOR = V4(0.0);
	} else if (S_colored_mask_tex( cell_uv).r > 0.5) {
		float2 pixel_fraction = frac(pixel_coord);
		COLOR = apply_yarn_style(base_color, pixel_fraction, cell_dx, cell_dy);
	} else {
		COLOR = base_color;
	}
}


float4 frag(v2f i):SV_Target{UV=i.uv;SCREEN_UV=i.screen.xy/i.screen.w;SCREEN_UV.y=1-SCREEN_UV.y;COLOR=1;GodotFragment();COLOR*=i.color;
#ifdef UNITY_UI_CLIP_RECT
COLOR.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
#endif
return COLOR;}
ENDCG
}

}
}
