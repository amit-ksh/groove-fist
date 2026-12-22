using Godot;
using RoninRumble.Fx.Core;

namespace RoninRumble.Fx;

/// <summary>
/// Autoload behind the retro look (ART_STYLE section 10). The 3D world renders at 1/<see cref="PixelSize"/> of the
/// window and is drawn back as square pixels with a dithered 16-bit palette, which also keeps the GPU cost low.
/// Every UI layer draws above it at native resolution in the bundled pixel font.
/// </summary>
public partial class RetroScreen : CanvasLayer
{
    private const string FontPath = "res://assets/fonts/RoninPixel.ttf";
    private const string ShaderPath = "res://assets/shaders/retro_screen.gdshader";

    /// <summary>The font's design grid: every UI size snaps to a whole multiple of it.</summary>
    public const int FontGrid = 8;

    private static readonly StringName PixelSizeParameter = new("pixel_size");
    private ShaderMaterial _material = null!;

    public int PixelSize { get; private set; } = 1;

    public override void _EnterTree()
    {
        // Above the 3D frame, below the root canvas (layer 0) and every UI CanvasLayer (layer 1 and up).
        Layer = -1;
        InstallFont();
    }

    public override void _Ready()
    {
        _material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
        var screen = new ColorRect { Material = _material, MouseFilter = Control.MouseFilterEnum.Ignore };
        screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(screen);
        GetViewport().SizeChanged += Apply;
        Apply();
    }

    private void Apply()
    {
        var viewport = GetViewport();
        PixelSize = RetroResolution.PixelSize((int)viewport.GetVisibleRect().Size.Y);
        // Bilinear at an exact 1/n scale lands each screen pixel's sample on one rendered texel.
        viewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
        viewport.Scaling3DScale = 1f / PixelSize;
        _material.SetShaderParameter(PixelSizeParameter, (float)PixelSize);
    }

    /// <summary>
    /// The font is the project theme font (gui/theme/custom_font), imported without antialiasing or hinting. Fixed
    /// size is not an import option, so it is set on the shared resource here, before any text is drawn: every
    /// requested size then renders as a whole multiple of the 8 px grid.
    /// </summary>
    private static void InstallFont()
    {
        var font = GD.Load<FontFile>(FontPath);
        font.FixedSize = FontGrid;
        font.FixedSizeScaleMode = TextServer.FixedSizeScaleMode.IntegerOnly;
        ThemeDB.FallbackFont = font;
    }
}
