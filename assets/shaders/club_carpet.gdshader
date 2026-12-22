// The club carpet round the dance floor (ART_STYLE section 12): deep navy with a scatter of neon confetti (rings,
// triangles and squiggles) that glows faintly, like an arcade carpet under blacklight. Procedural, no texture.
shader_type spatial;
render_mode specular_disabled;

uniform vec4 base : source_color = vec4(0.05, 0.035, 0.1, 1.0);
uniform float scale = 0.9;
uniform float glow = 0.16;
varying vec2 floor_position;

void vertex() {
    floor_position = VERTEX.xz;
}

float hash(vec2 q) {
    return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453);
}

void fragment() {
    vec2 p = floor_position * scale;
    vec2 cell = floor(p);
    vec2 f = fract(p) - 0.5;
    float kind = hash(cell);
    float angle = hash(cell + 3.1) * 6.2832;
    vec2 q = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle))) * (f + (vec2(hash(cell + 1.3), hash(cell + 7.7)) - 0.5) * 0.4);
    float aa = fwidth(p.x) * 1.5;
    float shape = 0.0;
    // Only about a third of the cells carry a shape, so the pattern stays a backdrop.
    if (kind < 0.1) {
        shape = 1.0 - smoothstep(0.035 - aa, 0.035 + aa, abs(length(q) - 0.17));   // a ring
    } else if (kind < 0.2) {
        vec2 t = abs(q);
        shape = 1.0 - smoothstep(-aa, aa, max(t.x * 0.866 + q.y * 0.5, -q.y) - 0.12);  // a triangle
    } else if (kind < 0.32) {
        shape = (1.0 - smoothstep(0.03 - aa, 0.03 + aa, abs(q.y - 0.07 * sin(q.x * 18.0)))) * step(abs(q.x), 0.24); // a squiggle
    }
    float pick = hash(cell + 11.0);
    vec3 neon = pick < 0.33 ? vec3(1.0, 0.25, 0.7) : (pick < 0.66 ? vec3(0.25, 0.9, 1.0) : vec3(1.0, 0.85, 0.25));
    // A faint woven texture so the navy never reads as flat plastic.
    float weave = 0.9 + 0.1 * hash(floor(floor_position * 24.0));
    ALBEDO = mix(base.rgb * weave, neon * 0.5, shape);
    EMISSION = neon * shape * glow;
    ROUGHNESS = 1.0;
}
