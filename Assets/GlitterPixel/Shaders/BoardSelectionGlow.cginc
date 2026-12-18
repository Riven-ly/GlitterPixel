#ifndef GLITTER_BOARD_SELECTION_GLOW_INCLUDED
#define GLITTER_BOARD_SELECTION_GLOW_INCLUDED

// GlitterBoardView packs exposed sides (L/R/T/B) and corners (TL/TR/BL/BR)
// into the state texture's blue channel. The glow stays inside the selected area.
float3 board_selection_glow(float3 base_rgb, float2 cell_uv, float2 pixel_size, float boundary)
{
    int edges = int(boundary * 255.0 + 0.5);
    int x_side = cell_uv.x < 0.5 ? 1 : 2;
    int y_side = cell_uv.y < 0.5 ? 4 : 8;
    int corner = x_side * (cell_uv.y < 0.5 ? 16 : 64);

    // Only the nearest corner and its two sides can be within half a cell.
    float2 inset = min(cell_uv, 1.0 - cell_uv);
    float dx = (edges & x_side) != 0 ? inset.x : 1.0;
    float dy = (edges & y_side) != 0 ? inset.y : 1.0;
    float diagonal = (edges & corner) != 0 ? length(inset) : 1.0;
    float dist = min(min(dx, dy), diagonal);

    float pulse = 0.5 + 0.5 * sin(_Time.y * (UNITY_TWO_PI / 1.5));
    float px = min(max(pixel_size.x, pixel_size.y), 0.4);
    float width = clamp(1.6 * px, 0.025, 0.17);
    float radius = clamp((5.0 + 3.0 * pulse) * px, 0.13, 0.5);
    float rim = 1.0 - smoothstep(width - 0.5 * px, width + 0.5 * px, dist);
    float halo = 1.0 - smoothstep(0.0, radius, dist);

    float3 shade = base_rgb * 0.83 + float3(0.11, 0.065, 0.015) * pulse;
    float3 glow = lerp(shade, float3(1.0, 0.58, 0.04), halo * (0.45 + 0.43 * pulse));
    float3 gold = lerp(float3(1.0, 0.72, 0.08), float3(1.0, 0.96, 0.66), pulse);
    return lerp(glow, gold, rim);
}

#endif
