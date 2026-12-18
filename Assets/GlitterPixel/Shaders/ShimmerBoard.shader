Shader "GlitterPixel/Shimmer" {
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
settle_pending("settle_pending",Float)=0
board_color_planes("board_color_planes",Float)=1.0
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
main_tex("main_tex",2D)="white" {}
pixel_data_tex("pixel_data_tex",2D)="white" {}
digit_tex("digit_tex",2D)="white" {}
board_viewport_uv_rect("board_viewport_uv_rect",Vector)=(0.0,0.0,1.0,1.0)
board_size("board_size",Vector)=(88.0,88.0,0,0)
scale("scale",Float)=1.0
max_scale("max_scale",Float)=8.583
alpha_multiplier("alpha_multiplier",Float)=1.0
digit_scale("digit_scale",Float)=0.8
border_color("border_color",Vector)=(0.14901961,0.14901961,0.14901961,1.0)
dynamic_color("dynamic_color",Vector)=(1.0,1.0,1.0,1.0)
using_property_on("using_property_on",Float)=0.0
flashing_pixel("flashing_pixel",Vector)=(-1.0,-1.0,0,0)
flashing_intensity("flashing_intensity",Float)=0.0
flashing_color("flashing_color",Vector)=(1.0,1.0,1.0,1.0)
hint_pulse_on("hint_pulse_on",Float)=0.0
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
#include "BoardSelectionGlow.cginc"
struct appdata { float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR; };
struct v2f { float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;float4 world:TEXCOORD1;float4 screen:TEXCOORD2; };
float4 _ClipRect;
v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;o.screen=ComputeScreenPos(o.vertex);return o;}

bool settle_pending;
float board_color_planes;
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
sampler2D main_tex;
sampler2D pixel_data_tex;
sampler2D digit_tex;
float4 board_viewport_uv_rect;
float2 board_size;
float scale;
float max_scale;
float alpha_multiplier;
float digit_scale;
float4 border_color;
float4 dynamic_color;
float using_property_on;
float2 flashing_pixel;
float flashing_intensity;
float4 flashing_color;
float hint_pulse_on;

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
float4 S_main_tex(float2 uv){float4 c=tex2D(main_tex,float2(uv.x,1-uv.y));return c;}
float4 L_main_tex(float2 uv,float lod){float4 c=tex2Dlod(main_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_main_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(main_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_pixel_data_tex(float2 uv){float4 c=tex2D(pixel_data_tex,float2(uv.x,1-uv.y));return c;}
float4 L_pixel_data_tex(float2 uv,float lod){float4 c=tex2Dlod(pixel_data_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_pixel_data_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(pixel_data_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}
float4 S_digit_tex(float2 uv){float4 c=tex2D(digit_tex,float2(uv.x,1-uv.y));return c;}
float4 L_digit_tex(float2 uv,float lod){float4 c=tex2Dlod(digit_tex,float4(uv.x,1-uv.y,0,lod));return c;}
float4 G_digit_tex(float2 uv,float2 dx,float2 dy){float4 c=tex2Dgrad(digit_tex,float2(uv.x,1-uv.y),float2(dx.x,-dx.y),float2(dy.x,-dy.y));return c;}








float2 board_color_uv(float2 cell_uv, float plane) {
	return float2(cell_uv.x, (cell_uv.y + plane) / max(board_color_planes, 1.0));
}

int board_pixel_mode(float value) {
	int state = int(value * 255.0 + 0.5);
	if (state == 0) { return 0; }
	if (state == 192) { return settle_pending ? 0 : 3; }
	return state == 255 ? 2 : 1;
}



float3 board_emphasis_color(float3 dynamic_rgb, float scale_factor) {
	float3 c = clamp(dynamic_rgb, 0.0, 1.0);
	float3 low = c * 12.92;
	float3 high = 1.055 * pow(c, V3(1.0 / 2.4)) - V3(0.055);
	float3 srgb = lerp(high, low, lessThanEqual(c, V3(0.0031308)));
	c = clamp(lerp(srgb, V3(204.0 / 255.0), scale_factor), 0.0, 1.0);
	low = c / 12.92;
	high = pow((c + V3(0.055)) / 1.055, V3(2.4));
	return lerp(high, low, lessThanEqual(c, V3(0.04045)));
}

float4 board_draw_digit(sampler2D atlas, int digit_value, int pixel_mode,
		float2 local_coord, float4 base_color, float digit_alpha) {
	float y_offset = pixel_mode == 1 ? 0.0 : 0.5;
	float2 tex_coord = local_coord;
	if (digit_value < 5) {
		tex_coord.x = tex_coord.x * 0.2 + float(digit_value) * 0.2;
		tex_coord.y = tex_coord.y * 0.25 + y_offset;
	} else {
		tex_coord.x = tex_coord.x * 0.2 + float(digit_value - 5) * 0.2;
		tex_coord.y = tex_coord.y * 0.25 + y_offset + 0.25;
	}
	float4 digit_color = SourceLod(atlas, clamp(tex_coord, 0.0, 1.0), 0.0);
	if (digit_color.a <= 0.1) { return base_color; }
	float3 ink = pixel_mode == 3 ? V3(1.0) : digit_color.rgb;
	return float4(lerp(base_color.rgb, ink, digit_color.a * digit_alpha),
		max(base_color.a, digit_color.a * digit_alpha));
}


float4 board_draw_number(sampler2D atlas, int digit_value, int pixel_mode,
		float2 pixel_fraction, float digit_scale_val, float4 out_color, float digit_alpha) {
		if (digit_value >= 100 && digit_value < 1000) {
			float h = digit_scale_val * 0.48;
			float w = h * 2.01;
			float2 cs = float2(0.5 - w * 0.5, 0.5 - h * 0.5);
			float2 ce = float2(0.5 + w * 0.5, 0.5 + h * 0.5);
			if (pixel_fraction.x >= cs.x && pixel_fraction.x <= ce.x
				&& pixel_fraction.y >= cs.y && pixel_fraction.y <= ce.y) {
				float2 lc = (pixel_fraction - cs);
				lc.x /= w;
				lc.y /= h;
				int hundreds = digit_value / 100;
				int tens = (digit_value / 10) % 10;
				int ones = digit_value % 10;
				if (lc.x < (1.0 / 3.0)) {
					out_color = board_draw_digit(atlas, hundreds, pixel_mode, float2(lc.x * 3.0, lc.y), out_color, digit_alpha);
				} else if (lc.x < (2.0 / 3.0)) {
					out_color = board_draw_digit(atlas, tens, pixel_mode, float2((lc.x - 1.0 / 3.0) * 3.0, lc.y), out_color, digit_alpha);
				} else {
					out_color = board_draw_digit(atlas, ones, pixel_mode, float2((lc.x - 2.0 / 3.0) * 3.0, lc.y), out_color, digit_alpha);
				}
			}
		} else if (digit_value > 9 && digit_value < 100) {
			float h = digit_scale_val * 0.7;
			float box_w = h * 0.67;
			float overlap = h * 0.12;
			float w = box_w * 2.0 - overlap;
			float2 cs = float2(0.5 - w * 0.5, 0.5 - h * 0.5);
			float2 ce = float2(0.5 + w * 0.5, 0.5 + h * 0.5);
			if (pixel_fraction.x >= cs.x && pixel_fraction.x <= ce.x
				&& pixel_fraction.y >= cs.y && pixel_fraction.y <= ce.y) {
				float ly = (pixel_fraction.y - cs.y) / h;
				int tens = digit_value / 10;
				int ones = digit_value - tens * 10;
				float tens_start_x = cs.x;
				float ones_start_x = tens_start_x + box_w - overlap;
				if (pixel_fraction.x <= tens_start_x + box_w) {
					out_color = board_draw_digit(atlas, tens, pixel_mode, float2((pixel_fraction.x - tens_start_x) / box_w, ly), out_color, digit_alpha);
				}
				if (pixel_fraction.x >= ones_start_x) {
					out_color = board_draw_digit(atlas, ones, pixel_mode, float2((pixel_fraction.x - ones_start_x) / box_w, ly), out_color, digit_alpha);
				}
			}
		} else {
			float h = digit_scale_val * 0.7;
			float w = h * 0.67;
			float2 cs = float2(0.5 - w * 0.5, 0.5 - h * 0.5);
			float2 ce = float2(0.5 + w * 0.5, 0.5 + h * 0.5);
			if (pixel_fraction.x >= cs.x && pixel_fraction.x <= ce.x
				&& pixel_fraction.y >= cs.y && pixel_fraction.y <= ce.y) {
				float2 lc = (pixel_fraction - cs);
				lc.x /= w;
				lc.y /= h;
				out_color = board_draw_digit(atlas, digit_value, pixel_mode, lc, out_color, digit_alpha);
			}
		}
	return out_color;
}

float board_scale_factor(float scale_value, float max_scale_value) {
	float target = min(2.5, max_scale_value);
	if (scale_value <= 1.0) { return 0.0; }
	return target <= 1.0 || scale_value >= target ? 1.0 : (scale_value - 1.0) / (target - 1.0);
}

float4 board_unfilled_neighbors(float4 states) {
	float4 unfilled = step(V4(0.25), states);
	if (settle_pending) {
		unfilled *= step(V4(0.002), abs(states - V4(192.0 / 255.0)));
	}
	return unfilled;
}











 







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
	float flash = index == shimmer_group_index ? shimmer_group_strength * 2.2 : 0.0;
	if (shimmer_wave >= 0.0) {
		float diagonal = (cell.x + cell.y) / max(dimensions.x + dimensions.y - 2.0, 1.0);
		flash = max(flash, (1.0 - smoothstep(.0, .17, abs(diagonal - shimmer_wave))) * shimmer_wave_tail);
	}
	result = lerp(result, V3(1.0), clamp(stars * .88 + flash * .22, 0.0, .94));
	return float4(result, base.a); 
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

void GodotFragment() {
	float2 pixel_coord_f = UV * board_size;
	
	float2 d_x = ddx(pixel_coord_f);
	float2 d_y = ddy(pixel_coord_f);
	if (SCREEN_UV.x < board_viewport_uv_rect.x
			|| SCREEN_UV.y < board_viewport_uv_rect.y
			|| SCREEN_UV.x >= board_viewport_uv_rect.z
			|| SCREEN_UV.y >= board_viewport_uv_rect.w) {
		discard;
	}
	float2 pixel_block_coord = clamp(floor(pixel_coord_f), V2(0.0), board_size - V2(1.0));
	
	
	float2 cell_center_uv = (pixel_block_coord + V2(0.5)) / board_size;
	float4 original_color = S_main_tex( board_color_uv(cell_center_uv, 0.0));
	float4 pixel_data = S_pixel_data_tex( cell_center_uv);

	
	int pixel_index = int(pixel_data.r * 255.0 + 0.5) + 1;

	
	
	int pixel_mode = board_pixel_mode(pixel_data.g);
	if (settle_pending && int(pixel_data.g * 255.0 + 0.5) == 192) {
		original_color = S_main_tex( board_color_uv(cell_center_uv, 1.0));
	}

	float2 pixel_fraction = frac(pixel_coord_f);

	
	float2 cell_pixel_footprint = max(abs(d_x) + abs(d_y), V2(0.000001));

	
	float interpolation_factor = 0.0;
	if (alpha_multiplier >= 0.95) {
		interpolation_factor = 0.0;
	} else if (alpha_multiplier <= 0.8) {
		interpolation_factor = 1.0;
	} else {
		interpolation_factor = (0.95 - alpha_multiplier) / (0.95 - 0.8);
	}

	
	
	float scale_factor = board_scale_factor(scale, max_scale);

	bool is_trans_pixel = original_color.a <= 0.001;
	float4 final_color = original_color;
	if (!is_trans_pixel) {
		if (pixel_mode == 0) {
			
			final_color = shimmer_apply(original_color, pixel_block_coord, pixel_fraction, cell_pixel_footprint, alpha_multiplier, pixel_index - 1, board_size);
		} else if (pixel_mode == 1 || using_property_on > 0.5) {
			
			
			
			
			float3 original_srgb = linear_to_srgb(original_color.rgb);
			float3 gray_color_srgb = lerp(original_srgb, V3(1.0), scale_factor);
			if (using_property_on > 0.5) {
				gray_color_srgb = lerp(original_srgb, V3(1.0), clamp(scale_factor, 0.0, 2.0 / 3.0));
			}
			final_color = float4(srgb_to_linear(gray_color_srgb), 1.0);
		} else if (pixel_mode == 2 || pixel_mode == 3) {
			float3 dynamic_srgb = linear_to_srgb(dynamic_color.rgb);
			float3 dyn_color_srgb = lerp(dynamic_srgb, V3(204.0 / 255.0), scale_factor);
			final_color = float4(srgb_to_linear(dyn_color_srgb), 1.0);
			if (pixel_mode == 2)
				final_color.rgb = board_selection_glow(final_color.rgb, pixel_fraction, cell_pixel_footprint, pixel_data.b);
		}
	}

	
	float2 current_pixel = floor(pixel_coord_f);
	bool can_flash = (hint_pulse_on > 0.5)
		? (pixel_mode != 0) : (pixel_mode == 2 || pixel_mode == 3);
	if (!is_trans_pixel && can_flash && all(current_pixel == flashing_pixel) && flashing_intensity > 0.0) {
		final_color.rgb = lerp(final_color.rgb, flashing_color.rgb, flashing_intensity);
	}

	float4 out_color = final_color;

	
	
	float4 edge_dist = float4(pixel_fraction.x, 1.0 - pixel_fraction.x,
		pixel_fraction.y, 1.0 - pixel_fraction.y);
	float4 half_line_width = cell_pixel_footprint.xxyy * 0.5;
	float4 antialias_half_width = cell_pixel_footprint.xxyy * 0.5;
	float4 edge_coverage = V4(1.0) - smoothstep(
		half_line_width - antialias_half_width,
		half_line_width + antialias_half_width,
		edge_dist);
	float border_alpha_factor = 0.0;
	
	if (interpolation_factor > 0.0 && any(greaterThan(edge_coverage, V4(0.0)))) {
		if (is_trans_pixel || pixel_mode == 0) {
			float2 texel_size = 1.0 / board_size;
			
			
			float4 neighbor_left = S_pixel_data_tex( cell_center_uv + float2(-texel_size.x, 0.0));
			float4 neighbor_right = S_pixel_data_tex( cell_center_uv + float2(texel_size.x, 0.0));
			float4 neighbor_up = S_pixel_data_tex( cell_center_uv + float2(0.0, -texel_size.y));
			float4 neighbor_down = S_pixel_data_tex( cell_center_uv + float2(0.0, texel_size.y));
			float4 neighbor_alpha = float4(
				neighbor_left.a, neighbor_right.a, neighbor_up.a, neighbor_down.a);
			float4 neighbor_mode = float4(
				neighbor_left.g, neighbor_right.g, neighbor_up.g, neighbor_down.g);
			
			float4 valid_neighbor = step(V4(0.001), neighbor_alpha) * board_unfilled_neighbors(neighbor_mode);
			
			edge_coverage *= valid_neighbor;
		}
		float vertical_coverage = max(edge_coverage.x, edge_coverage.y);
		float horizontal_coverage = max(edge_coverage.z, edge_coverage.w);
		border_alpha_factor = 1.0 - (1.0 - vertical_coverage) * (1.0 - horizontal_coverage);
	}

	
	
	float final_border_alpha = interpolation_factor * border_alpha_factor;
	out_color.rgb = lerp(out_color.rgb, border_color.rgb, final_border_alpha);
	out_color.a = max(out_color.a, final_border_alpha);

	
	if (pixel_mode != 0 && !is_trans_pixel) {
		out_color = board_draw_number(digit_tex, pixel_index, pixel_mode,
			pixel_fraction, digit_scale, out_color, scale_factor);
	}

	COLOR = out_color;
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
