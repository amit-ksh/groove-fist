// The arena floor (ART_STYLE section 12): a light-up disco floor of frosted glass tiles in chrome grout. Tiles light
// in a four-colour palette that re-deals on a steady pulse and sweeps in a slow diagonal wave; each lit tile is
// brightest at its centre, like a bulb under frosted glass. Around the hero the tiles stay dim inside a gold double
// ring, so the hero and the targeted enemy always read first. Spawn and kill ripples glow across it.
shader_type spatial;
render_mode specular_schlick_ggx;

uniform float tile_size = 1.5;
uniform vec4 pink : source_color = vec4(1.0, 0.25, 0.7, 1.0);
uniform vec4 cyan : source_color = vec4(0.25, 0.9, 1.0, 1.0);
uniform vec4 purple : source_color = vec4(0.6, 0.3, 1.0, 1.0);
uniform vec4 gold : source_color = vec4(1.0, 0.78, 0.3, 1.0);
uniform float lit_energy = 0.32;
uniform float idle_energy = 0.02;
// Steps per second the pattern re-deals at (140 BPM / 60, the run music's tempo; not synced to the audio).
uniform float pulse_rate = 2.333;
uniform float home_radius = 3.3;
// The mirror ball's reflections: small soft flecks that wheel slowly round the floor's centre.
uniform float fleck_turn_rate = 0.12;
uniform float fleck_energy = 0.45;
uniform vec4 spawn_color : source_color;
uniform vec4 kill_color : source_color = vec4(1.0, 0.85, 0.45, 1.0);
// xy: floor-local origin, z: expiry on the pausable clock, w: duration.
uniform vec4 spawn_ripple;
uniform vec4 kill_ripples[8];
uniform float ripple_time = -1.0;
varying vec2 floor_position;

void vertex() {
    floor_position = VERTEX.xz;
}

float hash(vec2 q) {
    return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453);
}

float ripple(vec2 at, vec4 pulse, float reach) {
    if (ripple_time >= pulse.z) {
        return 0.0;
    }
    float remaining = (pulse.z - ripple_time) / pulse.w;
    float radius = (1.0 - remaining) * reach;
    return (1.0 - smoothstep(0.0, 0.5, abs(length(at - pulse.xy) - radius))) * remaining;
}

float line(float v, float centre, float width) {
    float aa = fwidth(v);
    return 1.0 - smoothstep(width * 0.5 - aa, width * 0.5 + aa, abs(v - centre));
}

void fragment() {
    vec2 p = floor_position;
    vec2 cell = floor(p / tile_size);
    vec2 f = fract(p / tile_size);

    // Which tiles are lit: a fresh deal every pulse, plus a slow diagonal wave that lights a band across the floor.
    float step_index = floor(TIME * pulse_rate);
    // About one tile in five lights per deal: enough to dance, never enough to hide the fighters.
    float dealt = step(0.8, hash(cell + step_index * 1.7));
    float wave = smoothstep(0.88, 1.0, sin((cell.x - cell.y) * 0.55 - TIME * 1.6));
    float lit = max(dealt, wave);
    float pick = hash(cell * 1.31 + floor(step_index / 4.0));
    vec3 hue = pick < 0.25 ? pink.rgb : (pick < 0.5 ? cyan.rgb : (pick < 0.75 ? purple.rgb : gold.rgb));

    // Frosted glass: brightest at the tile's centre, with a soft rim.
    vec2 c = f - 0.5;
    float bulb = 1.0 - smoothstep(0.05, 0.62, length(c) * 1.25);
    float grout = max(line(f.x, 0.0, 0.06) + line(f.x, 1.0, 0.06), line(f.y, 0.0, 0.06) + line(f.y, 1.0, 0.06));
    grout = clamp(grout, 0.0, 1.0);

    // Calm round the hero: dim tiles inside the home ring.
    float r = length(p);
    float calm = smoothstep(home_radius - 0.4, home_radius + 0.6, r);
    float energy = mix(idle_energy, lit_energy, lit * mix(0.25, 1.0, calm));
    vec3 glow = hue * energy * (0.45 + 0.55 * bulb);

    // Dark glass, but light enough to catch the sweeping spots and the mirror ball's flecks.
    vec3 albedo = mix(vec3(0.09, 0.08, 0.12), vec3(0.55, 0.56, 0.62), grout);
    float ring = max(line(r, home_radius, 0.12), line(r, home_radius + 0.32, 0.05));
    albedo = mix(albedo, gold.rgb * 0.8, ring);
    glow = mix(glow, vec3(0.0), grout) + gold.rgb * ring * 0.35;

    // Mirror-ball flecks: polar cells (bands 1.3 m apart, sectors about 1.3 m long), about one in four holds a fleck.
    float angle = atan(p.y, p.x) + TIME * fleck_turn_rate;
    float band = floor(r / 1.3);
    float sectors = max(6.0, floor(6.2832 * (band + 0.5)));
    float sector = floor(angle / 6.2832 * sectors);
    vec2 fleck_cell = vec2(band, sector);
    float centre_angle = (sector + 0.5) / sectors * 6.2832 - TIME * fleck_turn_rate;
    vec2 centre = vec2(cos(centre_angle), sin(centre_angle)) * (band + 0.5) * 1.3;
    float fleck = step(0.75, hash(fleck_cell + 5.3)) * (1.0 - smoothstep(0.1, 0.2, length(p - centre)));
    glow += vec3(0.8, 0.85, 1.0) * fleck * fleck_energy;

    ALBEDO = albedo;
    METALLIC = max(grout, ring) * 0.85;
    ROUGHNESS = mix(0.18, 0.3, grout);
    SPECULAR = 0.7;
    EMISSION = glow;

    if (ripple_time >= 0.0) {
        vec3 response = spawn_color.rgb * ripple(p, spawn_ripple, 9.0) * 0.6;
        for (int i = 0; i < kill_ripples.length(); i++) {
            response = max(response, kill_color.rgb * ripple(p, kill_ripples[i], 15.0) * 0.6);
        }
        EMISSION += response;
    }
}
