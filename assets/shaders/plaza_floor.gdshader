// The arena floor (ART_STYLE section 11): a painted steampunk crossroads. Cobbled roads cross at the hero's ring,
// sandstone slabs fill the corners behind stone kerbs, and brass inlays (a double ring round the centre, lines
// down each road, round drain grates) catch the light. Spawn and kill ripples glow across it.
shader_type spatial;
render_mode specular_schlick_ggx;

uniform sampler2D cobbles : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D flagstones : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float road_half_width = 5.0;
uniform vec4 kerb_light : source_color = vec4(0.80, 0.74, 0.64, 1.0);
uniform vec4 kerb_shadow : source_color = vec4(0.25, 0.21, 0.22, 1.0);
uniform vec4 brass : source_color = vec4(0.80, 0.60, 0.30, 1.0);
uniform vec4 spawn_color : source_color;
uniform vec4 kill_color : source_color = vec4(1.0, 0.78, 0.42, 1.0);
// xy: floor-local origin, z: expiry on the pausable clock, w: duration.
uniform vec4 spawn_ripple;
uniform vec4 kill_ripples[8];
uniform float ripple_time = -1.0;
// Teal light pools under the crystal lamps: xy = position, z = radius.
uniform vec3 lamp_pools[10];
uniform vec4 pool_colour : source_color = vec4(0.45, 0.95, 0.88, 1.0);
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
    return (1.0 - smoothstep(0.0, 0.5, abs(length(at - pulse.xy) - radius))) * remaining;
}

// Anti-aliased band of `width` centred on `centre` along `v`.
// Cheap value noise for the puddles: smooth, tileless, no texture.
float hash(vec2 q) {
    return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453);
}

float value_noise(vec2 q) {
    vec2 i = floor(q);
    vec2 f = fract(q);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

float line(float v, float centre, float width) {
    float aa = fwidth(v);
    return 1.0 - smoothstep(width * 0.5 - aa, width * 0.5 + aa, abs(v - centre));
}

void fragment() {
    vec2 p = floor_position;
    vec2 a = abs(p);
    float w = road_half_width;
    float road = max(1.0 - step(w, a.x), 1.0 - step(w, a.y));
    vec3 colour = mix(texture(flagstones, p * 0.5).rgb * 0.88, texture(cobbles, p * 0.25).rgb, road);
    float metal = 0.0;

    // Kerbs: a lit stone lip on each corner block and a shadowed gutter along the road beside it.
    float corner = min(a.x, a.y) - w;
    if (road < 0.5) {
        float lip = 1.0 - smoothstep(0.22, 0.26, corner);
        colour = mix(colour, kerb_light.rgb * (0.92 + 0.08 * texture(flagstones, p * 0.7).r), lip);
    } else if ((a.x > w - 0.14 && a.y > w) || (a.y > w - 0.14 && a.x > w)) {
        colour = mix(colour, kerb_shadow.rgb, 0.7);
    }

    // Brass: a double ring round the hero's circle and a line down the centre of each road arm.
    float r = length(p);
    float inlay = max(line(r, 3.3, 0.12), line(r, 3.62, 0.05));
    float arm_ns = step(w, a.y) * line(p.x, 0.0, 0.08);
    float arm_ew = step(w, a.x) * line(p.y, 0.0, 0.08);
    inlay = max(inlay, max(arm_ns, arm_ew) * step(4.0, r));
    // Round drain grates on two arms: a brass rim and bars over a dark well.
    for (int i = 0; i < 2; i++) {
        vec2 at = i == 0 ? vec2(-2.5, -8.5) : vec2(8.5, 2.5);
        float d = length(p - at);
        if (d < 0.6) {
            float bars = line(fract((p.x - at.x) * 5.0), 0.5, 0.35);
            colour = mix(vec3(0.07, 0.06, 0.07), brass.rgb * 0.8, bars);
            inlay = max(inlay, line(d, 0.53, 0.12));
        }
    }
    // A mosaic in each inner corner block: a brass ring around a rosette of darker and lighter stone.
    vec2 cell = vec2(sign(p.x), sign(p.y)) * 8.6;
    float dc = length(p - cell);
    if (road < 0.5 && dc < 2.4) {
        float petals = 0.5 + 0.5 * cos(atan(p.y - cell.y, p.x - cell.x) * 8.0);
        float rosette = smoothstep(0.35, 0.65, petals) * (1.0 - smoothstep(1.3, 1.9, dc));
        colour = mix(colour, mix(colour * 0.62, kerb_light.rgb * 1.05, rosette), 1.0 - smoothstep(2.0, 2.05, dc));
        inlay = max(inlay, max(line(dc, 2.1, 0.09), line(dc, 0.45, 0.07)));
    }

    colour = mix(colour, brass.rgb * (0.85 + 0.3 * texture(cobbles, p * 1.7).r), inlay);
    metal = inlay;

    // Rain puddles in the cobbles' hollows: darker, wet and glossy, so they catch the light.
    float wet = smoothstep(0.68, 0.76, value_noise(p * 0.35) * 0.7 + value_noise(p * 1.3) * 0.3) * road * (1.0 - inlay);
    colour *= 1.0 - 0.38 * wet;

    ALBEDO = colour;
    METALLIC = metal * 0.85;
    ROUGHNESS = mix(mix(0.92, 0.35, metal), 0.08, wet);
    SPECULAR = mix(0.5, 0.9, wet);

    vec3 glow = vec3(0.0);
    for (int i = 0; i < lamp_pools.length(); i++) {
        if (lamp_pools[i].z > 0.0) {
            float fall = 1.0 - smoothstep(0.0, lamp_pools[i].z, length(p - lamp_pools[i].xy));
            glow += pool_colour.rgb * fall * fall * 0.22;
        }
    }

    EMISSION = glow;

    if (ripple_time >= 0.0) {
        vec3 response = spawn_color.rgb * ripple(p, spawn_ripple, 9.0) * 0.6;
        for (int i = 0; i < kill_ripples.length(); i++) {
            response = max(response, kill_color.rgb * ripple(p, kill_ripples[i], 15.0) * 0.6);
        }
        EMISSION += response;
    }
}
