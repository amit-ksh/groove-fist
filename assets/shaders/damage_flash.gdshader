shader_type canvas_item;
render_mode unshaded;

uniform sampler2D scene : hint_screen_texture, repeat_disable, filter_linear;
uniform float strength : hint_range(0.0, 1.0) = 0.0;
uniform vec3 danger : source_color = vec3(1.0, 0.08, 0.23);

void fragment() {
    vec2 p = SCREEN_UV * 2.0 - 1.0;
    float edge = smoothstep(0.36, 1.12, length(p * p));
    vec2 shift = p * SCREEN_PIXEL_SIZE * (3.0 * edge * strength * strength);
    vec3 frame = texture(scene, SCREEN_UV).rgb;
    frame.r = texture(scene, SCREEN_UV + shift).r;
    frame.b = texture(scene, SCREEN_UV - shift).b;
    COLOR = vec4(mix(frame, danger, 0.65 * edge * strength), edge);
}