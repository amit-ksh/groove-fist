// The slash (ART_STYLE section 11): a painted smear. A teal ribbon with a warm core sweeps across, its edges broken
// by brush strokes; a gold burst flashes at the impact and gold and teal shards fly out.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

instance uniform float age = 0.0;
uniform vec3 trail : source_color = vec3(0.36, 0.95, 0.9);
uniform vec3 burst : source_color = vec3(1.0, 0.8, 0.42);
uniform vec3 cherry : source_color = vec3(1.0, 0.72, 0.3);
uniform vec3 mint : source_color = vec3(0.4, 1.0, 0.92);
uniform sampler2D brush : hint_default_white, filter_linear_mipmap, repeat_enable;

void fragment() {
    vec2 p = UV * 2.0 - 1.0;
    float sweep = clamp(age / 0.15, 0.0, 1.0);
    float fade = 1.0 - smoothstep(0.5, 1.0, sweep);
    vec2 arc = p + vec2(0.0, 0.31);
    float angle = atan(arc.x, arc.y) - mix(-0.6, 1.25, sweep);
    float taper = max(0.0, 1.0 - abs(angle) * 0.61);
    float band = length(arc) - (0.57 + 0.11 * sweep + 0.085 * angle);
    float width = 0.128 * taper * (1.0 - sweep * 0.55);
    // Brush breakup: strokes run along the sweep and eat into the ribbon's edges.
    float stroke = texture(brush, vec2(angle * 0.9, band * 6.0) + vec2(age * 1.5, 0.0)).r;
    float ragged = width * (0.55 + 0.9 * stroke);
    float ribbon = 1.0 - smoothstep(ragged, ragged + 0.02, abs(band));
    float core = (1.0 - smoothstep(0.0, ragged * 0.6 + 0.006, abs(band))) * smoothstep(0.35, 0.65, stroke);
    float thread = 1.0 - smoothstep(0.0, 0.019, abs(band - width - 0.055));
    vec3 color = (trail * (ribbon + thread * 0.8) * 0.52 + vec3(core)) * fade * smoothstep(0.0, 0.15, taper);

    float r = length(p);
    float a = atan(p.y, p.x);
    float flash = 1.0 - smoothstep(0.025, 0.135, age);
    float spikes = pow(abs(cos(a * 5.0)), 8.0) * (0.23 + 0.13 * sin(a * 3.0));
    float radius = (0.17 + spikes) * flash;
    color += (burst * vec3(0.85, 0.68, 0.21) + vec3(1.0 - smoothstep(0.03, 0.19, r))) * flash
        * (1.0 - smoothstep(radius, radius + 0.02, r));

    float progress = clamp(age / 0.32, 0.0, 1.0);
    float sector = a * 12.0 / TAU + 6.0;
    float index = floor(sector);
    float random = fract(sin(index * 17.9) * 451.2);
    float distance_out = 0.22 + (0.42 + random * 0.27) * (1.0 - pow(1.0 - progress, 3.0));
    float across = fract(sector) - 0.3 - 0.35 * random;
    float shard = abs(r - distance_out) * 11.0 + abs(across) * 9.0;
    color += mix(cherry, mint, mod(index, 2.0)) * 0.85 * (1.0 - smoothstep(0.65, 1.0, shard)) * (1.0 - progress);
    ALBEDO = color;
    ALPHA = 1.0;
}