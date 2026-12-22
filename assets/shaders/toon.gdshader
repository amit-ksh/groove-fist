shader_type spatial;
render_mode ambient_light_disabled, specular_disabled, fog_disabled;

uniform vec4 tint : source_color = vec4(1.0);
uniform vec4 rim_color : source_color = vec4(1.0, 0.31, 0.847, 1.0);
uniform float rim_strength : hint_range(0.0, 0.5) = 0.13;
uniform float brightness : hint_range(0.5, 2.0) = 1.0;

void fragment() {
    ALBEDO = tint.rgb;
    float edge = 1.0 - max(dot(NORMAL, VIEW), 0.0);
    EMISSION = rim_color.rgb * smoothstep(0.55, 0.92, edge) * rim_strength;
}

void light() {
    // Only the key light sets the bands. Corner lights must not shift key colours.
    if (LIGHT_IS_DIRECTIONAL) {
        float facing = dot(NORMAL, LIGHT) * ATTENUATION;
        float band = facing < 0.28 ? 0.35 : (facing < 0.72 ? 0.70 : 1.0);
        DIFFUSE_LIGHT = vec3(band * brightness);
    }
}