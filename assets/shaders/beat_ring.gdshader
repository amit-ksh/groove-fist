// The hero's brass ring (GDD 5): it pulses on every beat, and each of its eight lanes lights in that lane's key
// colours as an enemy comes within two beats of arriving, brightest on the beat. Drawn on a flat quad.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix, fog_disabled;

uniform vec4 ring_color : source_color = vec4(1.0, 0.86, 0.6, 1.0);
uniform float radius = 2.4;
uniform float width = 0.11;
// 0 just after a beat's flash has faded, 1 on the beat.
uniform float pulse = 0.0;
// rgb = lane colour, a = how close its next enemy is (0 far, 1 arriving now).
uniform vec4 lanes[8];
varying vec2 local;

void vertex() {
    local = VERTEX.xz;
}

void fragment() {
    float r = length(local);
    float aa = fwidth(r);
    float band = width * (1.0 + 0.6 * pulse);
    float ring = 1.0 - smoothstep(band * 0.5 - aa, band * 0.5 + aa, abs(r - radius));
    // Lane 0 points north (-z); lanes run clockwise as seen from the camera.
    float angle = mod(atan(local.x, -local.y) + 6.2831853, 6.2831853);
    float sector = angle / 0.78539816;
    int lane = int(mod(floor(sector + 0.5), 8.0));
    float across = abs(fract(sector + 0.5) - 0.5) * 2.0;
    vec4 glow = lanes[lane];
    float arc = glow.a * (1.0 - smoothstep(0.55, 0.85, across));
    // A thicker lit arc on the ring, and a short soft wedge reaching out along the lane.
    float lit = arc * (1.0 - smoothstep(0.0, band * 2.2 + aa, abs(r - radius)));
    float wedge = arc * smoothstep(radius + 0.1, radius + 0.35, r) * (1.0 - smoothstep(radius + 0.35, radius + 1.6, r)) * 0.45;
    vec3 colour = mix(ring_color.rgb, glow.rgb, clamp(lit * 1.4, 0.0, 1.0));
    ALBEDO = colour * (1.0 + 0.8 * pulse + 1.2 * lit);
    ALPHA = clamp(ring * (0.75 + 0.25 * pulse) + lit + wedge, 0.0, 1.0);
}
