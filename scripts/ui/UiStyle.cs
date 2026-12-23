using Godot;
using GrooveFist.Audio;
using GrooveFist.Audio.Core;

namespace GrooveFist.Ui;

public static class UiStyle
{
    // ART_STYLE 13: club neon. White-pink text, sunset-gold titles, hot-pink selection and cyan tubing on deep violet.
    public static readonly Color Text = new(1f, 0.95f, 0.98f);
    public static readonly Color MutedText = new(0.76f, 0.7f, 0.88f);
    public static readonly Color Accent = new(1f, 0.82f, 0.32f);
    public static readonly Color Pink = new(1f, 0.27f, 0.7f);
    public static readonly Color Cyan = new(0.24f, 0.94f, 1f);
    public static readonly Color PanelFill = new(0.07f, 0.03f, 0.13f, 0.93f);
    public static readonly Color ButtonFill = new(0.13f, 0.06f, 0.22f, 0.9f);
    public static readonly Color ButtonEdge = new(0.5f, 0.36f, 0.72f);

    /// <summary>Labels this size and up are titles and use the disco display face (ART_STYLE section 13).</summary>
    public const int TitleSize = 28;

    private static Font? _display;

    public static Font Display => _display ??= GD.Load<Font>("res://assets/fonts/GrooveDisplay.ttf");

    public static PanelContainer CreatePanel(Vector2 minimumSize)
    {
        var panel = new PanelContainer { CustomMinimumSize = minimumSize };
        panel.AddThemeStyleboxOverride("panel", PanelStyle());
        return panel;
    }

    public static StyleBoxFlat PanelStyle() =>
        new()
        {
            BgColor = PanelFill,
            BorderColor = Cyan,
            BorderWidthLeft = 3,
            BorderWidthTop = 3,
            BorderWidthRight = 3,
            BorderWidthBottom = 3,
            CornerRadiusTopLeft = 18,
            CornerRadiusTopRight = 18,
            CornerRadiusBottomLeft = 18,
            CornerRadiusBottomRight = 18,
            // The shadow doubles as the tube's glow.
            ShadowColor = new Color(Cyan, 0.32f),
            ShadowSize = 18
        };

    public static Button CreateButton(string text)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(400, 56),
            FocusMode = Control.FocusModeEnum.All
        };
        StyleButton(button);
        AddSounds(button);
        return button;
    }

    /// <summary>A neon sign: dim violet tube at rest, lit hot pink with a glow when hovered or selected.</summary>
    public static void StyleButton(Button button, int fontSize = 26)
    {
        // A neon sign: dim violet tube at rest, lit hot pink with a glow when hovered or selected.
        button.AddThemeFontOverride("font", Display);
        button.AddThemeFontSizeOverride("font_size", fontSize);
        button.AddThemeColorOverride("font_color", MutedText);
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeColorOverride("font_focus_color", Colors.White);
        button.AddThemeColorOverride("font_pressed_color", Colors.White);
        button.AddThemeColorOverride("font_hover_pressed_color", Colors.White);
        button.AddThemeColorOverride("font_disabled_color", new Color(MutedText, 0.4f));
        var lit = CreateButtonStyle(new Color(Pink, 0.88f), new Color(1f, 0.7f, 0.9f), 2, Pink);
        button.AddThemeStyleboxOverride("normal", CreateButtonStyle(ButtonFill, ButtonEdge));
        button.AddThemeStyleboxOverride("hover", lit);
        button.AddThemeStyleboxOverride("pressed", lit);
        button.AddThemeStyleboxOverride("disabled", CreateButtonStyle(new Color(ButtonFill, 0.5f), new Color(ButtonEdge, 0.4f)));
        // Drawn under the text, over the resting tube, so keyboard focus lights the sign exactly like the mouse.
        button.AddThemeStyleboxOverride("focus", lit);
    }

    /// <summary>Navigation and confirm sounds. Focus set by code (a menu opening) stays silent.</summary>
    public static void AddSounds(Control control)
    {
        control.FocusEntered += () =>
        {
            if (IsNavigating())
            {
                SfxPlayer.Instance?.Play(SfxId.UiMove);
            }
        };
        if (control is BaseButton button)
        {
            button.Pressed += () => SfxPlayer.Instance?.Play(SfxId.UiSelect);
        }
    }

    public static void PlayBack() => SfxPlayer.Instance?.Play(SfxId.UiBack);

    public static void PlaySelect() => SfxPlayer.Instance?.Play(SfxId.UiSelect);

    /// <summary>Darkens the screen edges behind a menu so the title and buttons sit in a pool of light.</summary>
    public static TextureRect CreateVignette()
    {
        var gradient = new Gradient { Colors = new[] { new Color(0f, 0f, 0f, 0f), new Color(0.03f, 0.01f, 0.06f, 0.8f) }, Offsets = new[] { 0.35f, 1f } };
        var vignette = new TextureRect
        {
            Name = "Vignette", MouseFilter = Control.MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            Texture = new GradientTexture2D
            {
                Gradient = gradient, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.45f),
                FillTo = new Vector2(1.05f, 1.05f), Width = 256, Height = 256
            }
        };
        vignette.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return vignette;
    }

    private static bool IsNavigating() =>
        Input.IsActionPressed("ui_up") || Input.IsActionPressed("ui_down") ||
        Input.IsActionPressed("ui_left") || Input.IsActionPressed("ui_right") ||
        Input.IsActionPressed("ui_focus_next") || Input.IsActionPressed("ui_focus_prev");

    public static CheckButton CreateToggle(string text, bool value)
    {
        var toggle = new CheckButton { Text = text, ButtonPressed = value, FocusMode = Control.FocusModeEnum.All };
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" })
        {
            toggle.AddThemeColorOverride(state, Text);
        }

        toggle.AddThemeFontSizeOverride("font_size", 17);
        // No inner padding, so toggle text lines up with the labels above and below it.
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            toggle.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        toggle.AddThemeStyleboxOverride("focus", CreateButtonStyle(new Color(0f, 0f, 0f, 0f), Pink));
        // The default switch art is a faint grey dot on these panels; draw a neon one instead.
        toggle.AddThemeIconOverride("checked", SwitchOn ??= SwitchIcon(true));
        toggle.AddThemeIconOverride("unchecked", SwitchOff ??= SwitchIcon(false));
        toggle.AddThemeIconOverride("checked_disabled", SwitchOn);
        toggle.AddThemeIconOverride("unchecked_disabled", SwitchOff);
        AddSounds(toggle);
        return toggle;
    }

    private static Texture2D? SwitchOn;
    private static Texture2D? SwitchOff;

    /// <summary>A 46x24 pill switch, anti-aliased by distance: pink with the knob right when on, violet left when off.</summary>
    private static Texture2D SwitchIcon(bool on)
    {
        const int width = 46, height = 24;
        const float radius = height / 2f;
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        var track = on ? Pink : new Color(0.24f, 0.14f, 0.36f);
        var edge = on ? new Color(1f, 0.7f, 0.9f) : ButtonEdge;
        var knob = new Vector2(on ? width - radius : radius, radius);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                // Distance to the pill: the segment between the two end-cap centres, minus the radius.
                var nearest = new Vector2(Mathf.Clamp(p.X, radius, width - radius), radius);
                var pill = p.DistanceTo(nearest) - radius + 0.5f;
                var colour = pill > -2f ? edge : track;
                var dot = p.DistanceTo(knob) - (radius - 4f);
                if (dot < 0.5f)
                {
                    colour = colour.Lerp(Colors.White, Mathf.Clamp(0.5f - dot, 0f, 1f));
                }

                image.SetPixel(x, y, new Color(colour, Mathf.Clamp(0.5f - pill, 0f, 1f)));
            }
        }

        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>A slider whose track and fill read on the dark panels (the default theme's track is near-invisible).</summary>
    public static HSlider CreateSlider(double min, double max, double step, double value)
    {
        var slider = new HSlider
        {
            MinValue = min, MaxValue = max, Step = step, Value = value,
            CustomMinimumSize = new Vector2(0, 28), FocusMode = Control.FocusModeEnum.All
        };
        slider.AddThemeStyleboxOverride("slider", Track(new Color(0.2f, 0.12f, 0.3f)));
        slider.AddThemeStyleboxOverride("grabber_area", Track(Cyan));
        slider.AddThemeStyleboxOverride("grabber_area_highlight", Track(Pink));
        return slider;
    }

    private static StyleBoxFlat Track(Color color) => new()
    {
        BgColor = color,
        ContentMarginTop = 3,
        ContentMarginBottom = 3,
        CornerRadiusTopLeft = 3,
        CornerRadiusTopRight = 3,
        CornerRadiusBottomLeft = 3,
        CornerRadiusBottomRight = 3
    };

    public static Label CreateLabel(string text, int fontSize, Color color, HorizontalAlignment alignment = HorizontalAlignment.Left)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = alignment,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        if (fontSize >= TitleSize)
        {
            label.AddThemeFontOverride("font", Display);
            AddGlow(label, color);
        }

        return label;
    }

    /// <summary>A text box in the club style: a dark violet well with a dim tube, lit pink while typing.</summary>
    public static void StyleLineEdit(LineEdit input)
    {
        input.AddThemeColorOverride("font_color", Text);
        input.AddThemeColorOverride("font_placeholder_color", new Color(MutedText, 0.6f));
        input.AddThemeColorOverride("caret_color", Pink);
        input.AddThemeColorOverride("selection_color", new Color(Pink, 0.4f));
        input.AddThemeFontSizeOverride("font_size", 20);
        input.AddThemeStyleboxOverride("normal", Field(ButtonEdge));
        input.AddThemeStyleboxOverride("focus", Field(Pink));
        input.AddThemeStyleboxOverride("read_only", Field(new Color(ButtonEdge, 0.4f)));
    }

    private static StyleBoxFlat Field(Color border) => new()
    {
        BgColor = new Color(0.04f, 0.01f, 0.08f, 0.95f),
        BorderColor = border,
        BorderWidthLeft = 2,
        BorderWidthTop = 2,
        BorderWidthRight = 2,
        BorderWidthBottom = 2,
        CornerRadiusTopLeft = 10,
        CornerRadiusTopRight = 10,
        CornerRadiusBottomLeft = 10,
        CornerRadiusBottomRight = 10,
        ContentMarginLeft = 14,
        ContentMarginRight = 14,
        ContentMarginTop = 6,
        ContentMarginBottom = 6
    };

    /// <summary>A soft halo in the text's own colour, the way a neon sign bleeds into the dark around it.</summary>
    public static void AddGlow(Control control, Color color, int size = 10)
    {
        control.AddThemeColorOverride("font_outline_color", new Color(color, 0.28f));
        control.AddThemeConstantOverride("outline_size", size);
    }

    public static ColorRect CreateDimmer()
    {
        var dimmer = new ColorRect
        {
            Color = new Color(0.03f, 0.01f, 0.06f, 0.8f),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        dimmer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return dimmer;
    }

    private static StyleBoxFlat CreateButtonStyle(Color background, Color border, int borderWidth = 2, Color? glow = null)
    {
        return new StyleBoxFlat
        {
            ShadowColor = glow is { } halo ? new Color(halo, 0.45f) : Colors.Transparent,
            ShadowSize = glow is null ? 0 : 14,
            BgColor = background,
            BorderColor = border,
            BorderWidthLeft = borderWidth,
            BorderWidthTop = borderWidth,
            BorderWidthRight = borderWidth,
            BorderWidthBottom = borderWidth,
            CornerRadiusTopLeft = 28,
            CornerRadiusTopRight = 28,
            CornerRadiusBottomLeft = 28,
            CornerRadiusBottomRight = 28
        };
    }
}