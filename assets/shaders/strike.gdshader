shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

instance uniform float age = 0.0;
uniform vec3 trail : source_color = vec3(1.0, 0.514, 0.784);
uniform vec3 burst : source_color = vec3(1.0, 0.796, 0.416);
uniform vec3 cherry : source_color = vec3(1.0, 0.102, 0.302);
uniform vec3 mint : source_color = vec3(0.302, 1.0, 0.533);

void fragment() {
    vec2 p = UV * 2.0 - 1.0;
    float sweep = clamp(age / 0.15, 0.0, 1.0);
    float fade = 1.0 - smoothstep(0.5, 1.0, sweep);
    vec2 arc = p + vec2(0.0, 0.31);
    float angle = atan(arc.x, arc.y) - mix(-0.6, 1.25, sweep);
    float taper = max(0.0, 1.0 - abs(angle) * 0.61);
    float band = length(arc) - (0.57 + 0.11 * sweep + 0.085 * angle);
    float width = 0.128 * taper * (1.0 - sweep * 0.55);
    float ribbon = 1.0 - smoothstep(width, width + 0.012, abs(band));
    float core = 1.0 - smoothstep(0.0, width * 0.78 + 0.006, abs(band));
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