shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;

uniform vec4 ink : source_color = vec4(0.039216, 0.031373, 0.078431, 1.0);
uniform float width : hint_range(0.02, 0.035) = 0.035;

void vertex() {
    VERTEX += NORMAL * width;
}

void fragment() {
    ALBEDO = ink.rgb;
}