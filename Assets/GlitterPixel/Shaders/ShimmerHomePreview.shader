Shader "GlitterPixel/ShimmerHomePreview" {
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
shimmer_star_tex("shimmer_star_tex",2D)="white" {}
shimmer_star_states("shimmer_star_states",2D)="white" {}
shimmer_noise_distance("shimmer_noise_distance",2D)="white" {}
shimmer_star_states_enabled("shimmer_star_states_enabled",Float)=0
shimmer_time("shimmer_time",Float)=0.0
shimmer_noise_count("shimmer_noise_count",Float)=20
shimmer_noise_strength("shimmer_noise_strength",Float)=1.0
shimmer_radius_min("shimmer_radius_min",Float)=0.014
shimmer_radius_max("shimmer_radius_max",Float)=0.025
shimmer_group_index("shimmer_group_index",Float)=-1
shimmer_group_strength("shimmer_group_strength",Float)=0.0
shimmer_wave("shimmer_wave",Float)=-1.0
shimmer_wave_tail("shimmer_wave_tail",Float)=0.0
progress_tex("progress_tex",2D)="white" {}
colored_mask_tex("colored_mask_tex",2D)="white" {}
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

sampler2D shimmer_star_tex;
sampler2D shimmer_star_states;
sampler2D shimmer_noise_distance;
bool shimmer_star_states_enabled;
float shimmer_time;
int shimmer_noise_count;
float shimmer_noise_strength;
float shimmer_radius_min;
float shimmer_radius_max;
float4 shimmer_stars[16];
int shimmer_group_index;
float shimmer_group_strength;
float shimmer_wave;
float shimmer_wave_tail;
sampler2D progress_tex;
sampler2D colored_mask_tex;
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

float4 S_shimmer_star_tex(float2 uv){float4 c=tex2D(shimmer_star_tex,float2(uv.x,1-uv.y));return c;}
float4 L_shimmer_star_tex(float2 uv,float lod){float4 c=tex2Dlod(shimmer_star_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_shimmer_star_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(shimmer_star_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_shimmer_star_states(float2 uv){float4 c=tex2D(shimmer_star_states,float2(uv.x,1-uv.y));return c;}
float4 L_shimmer_star_states(float2 uv,float lod){float4 c=tex2Dlod(shimmer_star_states,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_shimmer_star_states(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(shimmer_star_states,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_shimmer_noise_distance(float2 uv){float4 c=tex2D(shimmer_noise_distance,float2(uv.x,1-uv.y));return c;}
float4 L_shimmer_noise_distance(float2 uv,float lod){float4 c=tex2Dlod(shimmer_noise_distance,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_shimmer_noise_distance(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(shimmer_noise_distance,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_progress_tex(float2 uv){float4 c=tex2D(progress_tex,float2(uv.x,1-uv.y));return c;}
float4 L_progress_tex(float2 uv,float lod){float4 c=tex2Dlod(progress_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_progress_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(progress_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_colored_mask_tex(float2 uv){float4 c=tex2D(colored_mask_tex,float2(uv.x,1-uv.y));return c;}
float4 L_colored_mask_tex(float2 uv,float lod){float4 c=tex2Dlod(colored_mask_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_colored_mask_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(colored_mask_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}












 







float shimmer_hash(float n) {
	float ipart = floor(n);
	float fpart = frac(n);
	float h = frac(ipart * 0.1031);
	h *= h + 33.33;
	h *= h + h;
	return frac(h + fpart * 0.1031);
}
float shimmer_hash2(float2 p) {
	float3 p3 = frac(V3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
	p3 += dot(p3, p3.yzx + 33.33);
	return frac((p3.x + p3.y) * p3.z);
}

float4 shimmer_noise_sample(float tile, float2 uv) {
	float2 origin = float2(mod(tile, 8.0), floor(tile / 8.0)) * 130.0;
	
	return L_shimmer_noise_distance( (origin + 1.0 + uv * 128.0) / 1040.0, 0.0);
}

float shimmer_noise(float2 cell, float2 fraction, float zoom_alpha) {
	
	
	float seed = shimmer_hash2(cell);
	float tile = floor(seed * 64.0);
	float2 uv = fraction;
	if (mod(floor(seed * 1024.0), 2.0) > .5) { uv.x = 1.0 - uv.x; }
	if (mod(floor(seed * 2048.0), 2.0) > .5) { uv.y = 1.0 - uv.y; }
	if (mod(floor(seed * 4096.0), 2.0) > .5) { uv = uv.yx; }
	float4 fixed_points = shimmer_noise_sample(tile, uv);
	float4 moving_points = shimmer_noise_sample(mod(tile + floor(shimmer_time * 25.0) * 17.0, 64.0), uv);
	float2 fixed_dist = zoom_alpha <= 0.0 ? fixed_points.ba : fixed_points.rg;
	float2 moving_dist = zoom_alpha <= 0.0 ? moving_points.ba : moving_points.rg;
	float distance_value = mod(floor(shimmer_time / .15), 2.0) < .5
		? min(moving_dist.x, fixed_dist.y) : min(fixed_dist.x, moving_dist.y);
	
	
	float2 grid_fraction = frac(uv * 128.0 + .5);
	float grid_variance = dot(grid_fraction, V2(1.0) - grid_fraction) / 16384.0;
	float distance_squared = max(0.0, distance_value * .0025 - grid_variance);
	float radius = lerp(shimmer_radius_min, shimmer_radius_max, zoom_alpha);
	return 1.0 - smoothstep(0.0, radius, sqrt(distance_squared));
}
float4 shimmer_apply(float4 base, float2 cell, float2 fraction, float2 footprint, float zoom_alpha, int index, float2 dimensions) {
	float noise_alpha = 0.0;
	if (shimmer_noise_count > 0) {
		noise_alpha = shimmer_noise(cell, fraction, zoom_alpha);
	}
	float3 result = lerp(base.rgb, V3(1.0), noise_alpha * shimmer_noise_strength);
	if (shimmer_star_states_enabled) {
		
		for (int y = -1; y <= 1; y++) {
			for (int x = -1; x <= 1; x++) {
				float2 neighbor = cell + float2(float(x), float(y));
				if (any(lessThan(neighbor, V2(0.0))) || any(greaterThanEqual(neighbor, dimensions))) { continue; }
				float4 state = L_shimmer_star_states( (neighbor + .5) / dimensions, 0.0);
				float diameter = state.b * 1.6;
				if (state.a <= .5 || diameter <= .001) { continue; }
				float2 local = (cell + fraction - neighbor - state.rg) / diameter + .5;
				if (any(lessThan(local, V2(0.0))) || any(greaterThan(local, V2(1.0)))) { continue; }
				float4 star_color = L_shimmer_star_tex( local, 0.0);
				result = lerp(result, star_color.rgb, star_color.a * state.b);
			}
		}
	}
	float stars = 0.0;
	for (int i = 12; i < 16; i++) {
		float4 star = shimmer_stars[i];
		if (star.z <= .001 || star.w <= .001) { continue; }
		float2 local = (cell + fraction - star.xy) / star.z + V2(.5);
		if (all(greaterThanEqual(local, V2(0.0))) && all(lessThanEqual(local, V2(1.0)))) {
			stars = max(stars, L_shimmer_star_tex( local, 0.0).a * star.w);
		}
	}
	float flash = index == shimmer_group_index ? shimmer_group_strength : 0.0;
	if (shimmer_wave >= 0.0) {
		float diagonal = (cell.x + cell.y) / max(dimensions.x + dimensions.y - 2.0, 1.0);
		flash = max(flash, (1.0 - smoothstep(.0, .17, abs(diagonal - shimmer_wave))) * shimmer_wave_tail);
	}
	result = lerp(result, V3(1.0), clamp(stars * .88 + flash * .22, 0.0, .94));
	return float4(result, base.a); 
}




void GodotFragment() {
	float2 coord = UV * board_size;
	float2 footprint = max(abs(ddx(coord)) + abs(ddy(coord)), V2(.00001));
	float2 cell = clamp(floor(coord), V2(0.0), board_size - V2(1.0));
	float2 uv = (cell + V2(.5)) / board_size;
	float4 base = S_progress_tex( uv);
	if (base.a > .001 && S_colored_mask_tex( uv).r > .5) {
		base = shimmer_apply(base, cell, frac(coord), footprint, 1.0, -2, board_size);
	}
	COLOR = base;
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
