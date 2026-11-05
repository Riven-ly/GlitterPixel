Shader "GlitterPixel/GemHomePreview" {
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
palette_gem_bg_tex("palette_gem_bg_tex",2D)="white" {}
palette_gem_highlight_tex("palette_gem_highlight_tex",2D)="white" {}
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
sampler2D palette_gem_bg_tex;
sampler2D palette_gem_highlight_tex;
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
float4 S_palette_gem_bg_tex(float2 uv){float4 c=tex2D(palette_gem_bg_tex,float2(uv.x,1-uv.y));return c;}
float4 L_palette_gem_bg_tex(float2 uv,float lod){float4 c=tex2Dlod(palette_gem_bg_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_palette_gem_bg_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(palette_gem_bg_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_palette_gem_highlight_tex(float2 uv){float4 c=tex2D(palette_gem_highlight_tex,float2(uv.x,1-uv.y));return c;}
float4 L_palette_gem_highlight_tex(float2 uv,float lod){float4 c=tex2Dlod(palette_gem_highlight_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_palette_gem_highlight_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(palette_gem_highlight_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}




float4 gem_apply_dark_highlight(float4 mask, float3 original_rgb) {
	float value = max(original_rgb.r, max(original_rgb.g, original_rgb.b));
	if (value >= 0.28) {
		return mask;
	}
	float dark_weight = 1.0 - smoothstep(0.12, 0.28, value);
	float face = smoothstep(0.25, 0.75,
		dot(mask.rgb, float3(0.299, 0.587, 0.114)));
	mask.a = min(1.0, mask.a * (1.0 + 0.30 * dark_weight * face));
	return mask;
}












float3 linear_to_srgb(float3 color) {
	float3 c = clamp(color, 0.0, 1.0);
	float3 low = c * 12.92;
	float3 high = 1.055 * pow(c, V3(1.0 / 2.4)) - V3(0.055);
	return lerp(high, low, lessThanEqual(c, V3(0.0031308)));
}


float3 srgb_to_linear(float3 color) {
	float3 c = clamp(color, 0.0, 1.0);
	float3 low = c / 12.92;
	float3 high = pow((c + V3(0.055)) / 1.055, V3(2.4));
	return lerp(high, low, lessThanEqual(c, V3(0.04045)));
}


float4 apply_palette_gem_style(float4 original_color, float2 pixel_fraction,
		float2 cell_dx, float2 cell_dy) {
	float2 gem_uv = clamp(pixel_fraction, V2(0.0), V2(1.0));
	float4 base_sample = G_palette_gem_bg_tex( gem_uv, cell_dx, cell_dy);
	float4 highlight = G_palette_gem_highlight_tex( gem_uv, cell_dx, cell_dy);
	highlight = gem_apply_dark_highlight(highlight, original_color.rgb);
	float3 original_srgb = linear_to_srgb(original_color.rgb);
	float3 base_srgb = linear_to_srgb(base_sample.rgb) * original_srgb;
	float3 highlight_srgb = linear_to_srgb(highlight.rgb);
	float4 body = float4(base_srgb, base_sample.a * original_color.a);
	float out_alpha = highlight.a + body.a * (1.0 - highlight.a);
	float3 premultiplied = highlight_srgb * highlight.a
		+ body.rgb * body.a * (1.0 - highlight.a);
	float3 gem_rgb = out_alpha > 0.0001 ? premultiplied / out_alpha : V3(0.0);
	float3 final_srgb = gem_rgb * out_alpha + original_srgb * (1.0 - out_alpha);
	float final_alpha = out_alpha + original_color.a * (1.0 - out_alpha);
	return float4(srgb_to_linear(final_srgb), final_alpha);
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
		COLOR = apply_palette_gem_style(base_color, pixel_fraction, cell_dx, cell_dy);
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
