shader_type spatial;
render_mode specular_disabled;

uniform vec4 tile_color : source_color = vec4(0.129412, 0.105882, 0.141176, 1.0);
uniform vec4 grout_color : source_color = vec4(0.043137, 0.031373, 0.050980, 1.0);
uniform float tile_size : hint_range(1.0, 3.0) = 1.666667;
uniform float grout_width : hint_range(0.05, 0.2) = 0.105;
uniform vec4 spawn_color : source_color;
uniform vec4 kill_color : source_color = vec4(1.0, 0.514, 0.784, 1.0);
// xy: floor-local origin, z: expiry on the pausable clock, w: duration.
uniform vec4 spawn_ripple;
uniform vec4 kill_ripples[8];
uniform float ripple_time = -1.0;
// Corner light pools: Godot's omni falloff and Lambert term for lights 3 m above the corners, evaluated here
// instead of as four clustered OmniLight3Ds (about 4 ms of GPU time on integrated graphics at 1080p).
uniform vec4 pool_pink : source_color = vec4(1.0, 0.309804, 0.847059, 1.0);
uniform vec4 pool_amber : source_color = vec4(1.0, 0.756863, 0.301961, 1.0);
uniform float pool_corner = 14.0;
uniform float pool_height = 3.0;
uniform float pool_range = 9.0;
varying vec2 floor_position;

void vertex() {
    floor_position = VERTEX.xz;
}

float ripple(vec4 pulse, float reach) {
    if (ripple_time >= pulse.z) {
        return 0.0;
    }
    float remaining = (pulse.z - ripple_time) / pulse.w;
    float radius = (1.0 - remaining) * reach;
    float offset = abs(length(floor_position - pulse.xy) - radius);
    return (1.0 - smoothstep(0.0, 0.65, offset)) * remaining;
}

vec3 pool(vec2 corner, vec3 color, float energy) {
    vec2 offset = floor_position - corner;
    float distance_squared = dot(offset, offset) + pool_height * pool_height;
    float window = max(1.0 - distance_squared * distance_squared / pow(pool_range, 4.0), 0.0);
    // Godot scales light energy by PI, which cancels Lambert's 1/PI.
    return color * energy * window * window * pool_height / distance_squared;
}

void fragment() {
    vec2 cell = floor_position / tile_size;
    vec2 edge = (0.5 - abs(fract(cell) - 0.5)) * tile_size;
    vec2 aa = fwidth(floor_position) * 0.5;
    vec2 half_gap = vec2(grout_width * 0.5);
    vec2 coverage = smoothstep(half_gap - aa, half_gap + aa, edge);
    float tile = coverage.x * coverage.y;
    float variation = fract(sin(dot(floor(cell), vec2(12.9898, 78.233))) * 43758.5453);
    float center = 1.0 - smoothstep(2.0, 19.0, length(floor_position));
    vec3 stone = tile_color.rgb * (1.65 + 0.25 * variation + 0.9 * center);
    stone *= vec3(1.32, 1.24, 0.9);
    ALBEDO = mix(grout_color.rgb, stone, tile);
    ROUGHNESS = 1.0;
    float c = pool_corner;
    vec3 pools = pool(vec2(-c, -c), pool_pink.rgb, 5.8) + pool(vec2(c, -c), pool_amber.rgb, 4.6)
        + pool(vec2(c, c), pool_pink.rgb, 5.8) + pool(vec2(-c, c), pool_amber.rgb, 4.6);
    EMISSION = ALBEDO * pools;

    if (ripple_time >= 0.0) {
        vec3 response = spawn_color.rgb * ripple(spawn_ripple, 9.0) * 0.14;
        for (int i = 0; i < kill_ripples.length(); i++) {
            response = max(response, kill_color.rgb * ripple(kill_ripples[i], 15.0) * 0.16);
        }
        EMISSION += response * tile;
    }
}