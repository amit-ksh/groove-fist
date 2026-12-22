// An arcade cabinet's screen (ART_STYLE section 12): an original attract-mode loop of stepping invader-like blocks,
// a scrolling starfield and a score bar, under scanlines and a CRT vignette. Each cabinet's world position offsets
// the loop, so no two screens show the same frame.
shader_type spatial;
render_mode unshaded;

uniform vec4 tint_a : source_color = vec4(0.25, 1.0, 0.75, 1.0);
uniform vec4 tint_b : source_color = vec4(1.0, 0.3, 0.75, 1.0);
uniform float energy = 1.6;
varying vec3 world;
varying vec2 local;

void vertex() {
    world = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
    local = VERTEX.xy;
}

float hash(vec2 q) {
    return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453);
}

void fragment() {
    float seed = hash(floor(world.xz * 3.0));
    float t = TIME + seed * 40.0;
    // Map from the cabinet's own space (build_club.py: the screen is 0.6 m wide, centred 1.58 m up), not the cube's
    // UVs, so the picture fills the glass exactly.
    vec2 uv = clamp(vec2((local.x + 0.3) / 0.6, 1.0 - (local.y - 1.35) / 0.47), 0.0, 1.0);
    vec3 colour = vec3(0.01, 0.0, 0.03);
    // Starfield scrolling down.
    vec2 star_cell = floor(vec2(uv.x * 24.0, uv.y * 18.0 + t * 3.0));
    colour += vec3(0.6) * step(0.93, hash(star_cell)) * 0.6;
    // A formation of blocky creatures that steps sideways on a beat.
    float step_x = floor(mod(t * 2.0, 8.0)) / 8.0 - 0.25;
    vec2 grid = (uv - vec2(0.2 + step_x * 0.3, 0.15)) * vec2(10.0, 12.0);
    if (grid.x > 0.0 && grid.x < 6.0 && grid.y > 0.0 && grid.y < 3.0) {
        vec2 cell = fract(grid);
        vec2 pixel = floor(cell * 5.0);
        // Mirrored left to right, one design per row: reads as a little creature, not noise.
        float shape = step(0.4, hash(vec2(abs(pixel.x - 2.0), pixel.y) + floor(grid.y) * 7.0));
        colour = mix(colour, mix(tint_a.rgb, tint_b.rgb, step(1.5, grid.y)), shape * step(0.1, cell.y));
    }
    // The player's ship at the bottom and a score bar at the top.
    float ship = step(abs(uv.x - (0.5 + 0.3 * sin(t * 1.3))), 0.05) * step(0.82, uv.y) * step(uv.y, 0.88);
    colour = mix(colour, vec3(1.0, 0.9, 0.3), ship);
    colour = mix(colour, tint_b.rgb, step(uv.y, 0.06) * step(0.08, uv.x) * step(uv.x, 0.08 + 0.4 * fract(t * 0.05)));
    // Scanlines and a soft vignette.
    colour *= 0.75 + 0.25 * sin(uv.y * 300.0);
    vec2 v = uv * 2.0 - 1.0;
    colour *= 1.0 - 0.35 * dot(v, v);
    ALBEDO = colour * energy;
}
