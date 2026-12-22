// Warden finisher (ART_STYLE section 7): a full-circle red ribbon sweeps clockwise around the hero, then a
// shockwave ring races outward. Drawn on one floor-aligned quad centred on the hero; `age` is per instance.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, fog_disabled, depth_draw_never;

instance uniform float age = 10.0;
uniform float sweep_seconds = 0.28;
uniform float wave_seconds = 0.7;
uniform vec4 ribbon : source_color = vec4(1.0, 0.165, 0.302, 1.0);
uniform vec4 core : source_color = vec4(1.0, 0.86, 0.9, 1.0);
// Lowered by the "Reduce flashes" setting.
uniform float intensity : hint_range(0.0, 1.0) = 1.0;

void fragment() {
    vec2 p = UV * 2.0 - 1.0;
    float r = length(p);
    // 0 at north (-Z, top of screen), increasing clockwise as seen from the camera.
    float angle = fract(atan(p.x, -p.y) / TAU);
    float sweep = clamp(age / sweep_seconds, 0.0, 1.0);
    float fade = 1.0 - smoothstep(sweep_seconds, sweep_seconds + 0.4, age);
    float aa = fwidth(r);
    float band = smoothstep(0.5 - aa, 0.55, r) * (1.0 - smoothstep(0.68, 0.74 + aa, r));
    float revealed = 1.0 - smoothstep(sweep - 0.004, sweep, angle);
    float head = 0.35 + 0.65 * smoothstep(sweep - 0.3, sweep, angle);
    float centre_line = 1.0 - smoothstep(0.0, 0.03, abs(r - 0.615));
    vec3 ribbon_colour = mix(ribbon.rgb, core.rgb, centre_line) * band * revealed * head * fade * 2.4;

    float t = clamp((age - sweep_seconds * 0.7) / wave_seconds, 0.0, 1.0);
    float wave_radius = mix(0.12, 1.0, t);
    float wave = (1.0 - smoothstep(0.0, 0.045 + aa, abs(r - wave_radius))) * (1.0 - t) * step(0.0001, t);

    ALBEDO = (ribbon_colour + core.rgb * wave * 1.6) * intensity;
}
