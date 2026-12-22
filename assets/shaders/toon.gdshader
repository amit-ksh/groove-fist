// Painted-figure shading (ART_STYLE section 11): three light levels whose edges are broken by brush strokes, warm
// light against cool blue-violet shadow, and a faint stroke variation in the colour itself. Strokes are mapped in
// object space so they stay on the body as it moves. Only the key light sets the levels, and light colour is
// ignored, so key colours stay true under every grade.
shader_type spatial;
render_mode ambient_light_disabled, specular_disabled, fog_disabled;

uniform vec4 tint : source_color = vec4(1.0);
uniform vec4 rim_color : source_color = vec4(1.0, 0.31, 0.847, 1.0);
uniform float rim_strength : hint_range(0.0, 0.5) = 0.13;
uniform float brightness : hint_range(0.5, 2.0) = 1.0;
uniform sampler2D brush : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform float brush_scale = 2.6;
uniform vec4 shadow_tint : source_color = vec4(0.46, 0.5, 0.74, 1.0);
uniform vec4 light_tint : source_color = vec4(1.0, 0.97, 0.9, 1.0);

varying vec3 local_position;
varying vec3 local_normal;

void vertex() {
    local_position = VERTEX;
    local_normal = NORMAL;
}

float stroke(vec3 position, vec3 normal) {
    vec3 weights = abs(normal) + 0.001;
    weights /= weights.x + weights.y + weights.z;
    return texture(brush, position.yz * brush_scale).r * weights.x
        + texture(brush, position.xz * brush_scale).r * weights.y
        + texture(brush, position.xy * brush_scale).r * weights.z;
}

void fragment() {
    ALBEDO = tint.rgb * (0.92 + 0.16 * stroke(local_position, local_normal));
    float edge = 1.0 - max(dot(NORMAL, VIEW), 0.0);
    EMISSION = rim_color.rgb * smoothstep(0.55, 0.92, edge) * rim_strength;
}

void light() {
    if (LIGHT_IS_DIRECTIONAL) {
        float s = stroke(local_position, local_normal) - 0.5;
        float facing = dot(NORMAL, LIGHT) * ATTENUATION + s * 0.4;
        float lit = 0.5 * smoothstep(0.16, 0.24, facing) + 0.5 * smoothstep(0.6, 0.68, facing);
        DIFFUSE_LIGHT = mix(shadow_tint.rgb * 0.62, light_tint.rgb, lit) * brightness;
    }
}
