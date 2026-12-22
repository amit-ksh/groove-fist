// Rounded frame around a combo tag's pip row, billboarded like the Label3D pips it surrounds.
shader_type spatial;
render_mode unshaded, depth_test_disabled, cull_disabled, shadows_disabled, fog_disabled;

uniform vec4 color : source_color = vec4(1.0, 0.231, 0.361, 1.0);
uniform vec4 fill : source_color = vec4(0.039, 0.031, 0.078, 0.55);
// Quad size in local units, so the border keeps a constant width whatever the row length.
uniform vec2 size = vec2(2.0, 1.0);
uniform float thickness = 0.07;
uniform float radius = 0.22;

void vertex() {
    MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
    MODELVIEW_MATRIX = MODELVIEW_MATRIX * mat4(
        vec4(length(MODEL_MATRIX[0].xyz), 0.0, 0.0, 0.0),
        vec4(0.0, length(MODEL_MATRIX[1].xyz), 0.0, 0.0),
        vec4(0.0, 0.0, length(MODEL_MATRIX[2].xyz), 0.0),
        vec4(0.0, 0.0, 0.0, 1.0));
    MODELVIEW_NORMAL_MATRIX = mat3(MODELVIEW_MATRIX);
}

void fragment() {
    vec2 half_size = size * 0.5;
    vec2 q = abs(UV * size - half_size) - (half_size - radius);
    float outside = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
    float aa = fwidth(outside);
    float shape = 1.0 - smoothstep(-aa, aa, outside);
    float border = smoothstep(-thickness - aa, -thickness + aa, outside);
    ALBEDO = mix(fill.rgb, color.rgb, border);
    ALPHA = shape * mix(fill.a, color.a, border);
}
