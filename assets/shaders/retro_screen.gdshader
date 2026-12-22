// The 16-bit look (ART_STYLE section 10): the 3D frame, already rendered at 1/pixel_size resolution, is drawn
// as square pixels and reduced to a console-like palette with ordered (Bayer 4x4) dithering. It sits on a
// CanvasLayer below every UI layer, so text and tags stay sharp.
shader_type canvas_item;

uniform sampler2D screen : hint_screen_texture, filter_nearest;
uniform float pixel_size = 3.0;
// Levels per channel: 8 is the 9-bit colour of early-90s consoles, 32 the 15-bit of the later ones.
uniform float levels = 12.0;
uniform float dither_strength = 0.75;

const float BAYER[16] = float[](
    0.0, 8.0, 2.0, 10.0,
    12.0, 4.0, 14.0, 6.0,
    3.0, 11.0, 1.0, 9.0,
    15.0, 7.0, 13.0, 5.0);

void fragment() {
    vec2 screen_size = 1.0 / SCREEN_PIXEL_SIZE;
    vec2 cell = floor(SCREEN_UV * screen_size / pixel_size);
    vec2 uv = min((cell + 0.5) * pixel_size, screen_size - 0.5) * SCREEN_PIXEL_SIZE;
    vec3 colour = texture(screen, uv).rgb;
    int index = int(mod(cell.y, 4.0)) * 4 + int(mod(cell.x, 4.0));
    float threshold = (BAYER[index] + 0.5) / 16.0 - 0.5;
    float steps = levels - 1.0;
    colour = floor(colour * steps + 0.5 + threshold * dither_strength) / steps;
    COLOR = vec4(clamp(colour, 0.0, 1.0), 1.0);
}
