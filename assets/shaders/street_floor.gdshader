// The arena floor (ART_STYLE section 10): a street intersection in pixel art. Two crossing roads of asphalt,
// concrete sidewalk on the corners with kerbs, zebra crossings, a double yellow centre line and manholes.
// Everything is snapped to a grid of `texels_per_metre`, so markings have hard pixel edges like the textures.
shader_type spatial;
render_mode specular_disabled;

uniform sampler2D asphalt : source_color, filter_nearest, repeat_enable;
uniform sampler2D sidewalk : source_color, filter_nearest, repeat_enable;
uniform float texels_per_metre = 8.0;
uniform float road_half_width = 5.0;
uniform vec4 paint_white : source_color = vec4(0.88, 0.87, 0.84, 1.0);
uniform vec4 paint_yellow : source_color = vec4(0.93, 0.75, 0.24, 1.0);
uniform vec4 kerb_light : source_color = vec4(0.78, 0.74, 0.68, 1.0);
uniform vec4 kerb_dark : source_color = vec4(0.27, 0.25, 0.3, 1.0);
uniform vec4 iron : source_color = vec4(0.22, 0.22, 0.27, 1.0);
uniform vec4 spawn_color : source_color;
uniform vec4 kill_color : source_color = vec4(1.0, 0.514, 0.784, 1.0);
// xy: floor-local origin, z: expiry on the pausable clock, w: duration.
uniform vec4 spawn_ripple;
uniform vec4 kill_ripples[8];
uniform float ripple_time = -1.0;
varying vec2 floor_position;

void vertex() {
    floor_position = VERTEX.xz;
}

float ripple(vec2 at, vec4 pulse, float reach) {
    if (ripple_time >= pulse.z) {
        return 0.0;
    }
    float remaining = (pulse.z - ripple_time) / pulse.w;
    float radius = (1.0 - remaining) * reach;
    // A hard two-texel ring: pixel art has no soft falloff.
    return step(abs(length(at - pulse.xy) - radius), 2.0 / texels_per_metre) * remaining;
}

// 1 inside the axis-aligned band [lo, hi) on `v`, in texel-snapped metres.
float band(float v, float lo, float hi) {
    return step(lo, v) * (1.0 - step(hi, v));
}

void fragment() {
    float t = 1.0 / texels_per_metre;
    vec2 p = (floor(floor_position * texels_per_metre) + 0.5) * t;
    vec2 a = abs(p);
    float w = road_half_width;
    float road_ns = 1.0 - step(w, a.x);
    float road_ew = 1.0 - step(w, a.y);
    float road = max(road_ns, road_ew);
    vec3 colour = mix(texture(sidewalk, p * 0.25).rgb, texture(asphalt, p * 0.25).rgb, road);

    // Kerbs: a light lip on the sidewalk side and a dark gutter on the road side of each corner block.
    if (road < 0.5) {
        float lip = min(a.x, a.y) - w;
        colour = mix(colour, kerb_light.rgb, band(lip, 0.0, 2.0 * t));
    } else if ((a.x > w - t && a.y > w) || (a.y > w - t && a.x > w)) {
        colour = kerb_dark.rgb;
    }

    // Per arm: `along` runs out from the centre, `across` spans the road.
    float along = road_ns > 0.5 && a.y > w ? a.y : a.x;
    float across = road_ns > 0.5 && a.y > w ? p.x : p.y;
    bool on_arm = road > 0.5 && (a.x > w || a.y > w);
    if (on_arm) {
        // Zebra crossing just outside the junction: 3-texel stripes every 6 texels, inset from the kerbs.
        float stripe = band(mod(across + w, 6.0 * t), 0.0, 3.0 * t) * band(abs(across), 0.0, w - 3.0 * t);
        float crossing = band(along, w + 4.0 * t, w + 2.0);
        // Stop line, then the double yellow centre line out to the arena edge.
        float stop_line = band(along, w + 2.0 + 4.0 * t, w + 2.0 + 6.0 * t) * band(abs(across), 0.0, w - 3.0 * t);
        float centre = band(along, w + 2.0 + 10.0 * t, 99.0)
            * (band(abs(across), 1.0 * t, 2.0 * t) + band(abs(across), 3.0 * t, 4.0 * t));
        colour = mix(colour, paint_white.rgb, max(stripe * crossing, stop_line));
        colour = mix(colour, paint_yellow.rgb, min(centre, 1.0));
    }

    // Manholes on two of the arms: an iron disc with a rim and cross-hatching.
    for (int i = 0; i < 2; i++) {
        vec2 centre_at = i == 0 ? vec2(-2.5, -8.5) : vec2(8.5, 2.5);
        float r = length(p - centre_at);
        if (r < 0.62) {
            vec2 hatch = floor((p - centre_at) * texels_per_metre);
            colour = r > 0.48 ? kerb_dark.rgb : (mod(hatch.x + hatch.y, 2.0) < 1.0 ? iron.rgb : iron.rgb * 1.35);
        }
    }

    ALBEDO = colour;
    ROUGHNESS = 1.0;

    if (ripple_time >= 0.0) {
        vec3 response = spawn_color.rgb * ripple(p, spawn_ripple, 9.0) * 0.5;
        for (int i = 0; i < kill_ripples.length(); i++) {
            response = max(response, kill_color.rgb * ripple(p, kill_ripples[i], 15.0) * 0.5);
        }
        EMISSION = response;
    }
}
