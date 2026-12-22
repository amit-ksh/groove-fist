using Godot;
using RoninRumble.Audio;
using RoninRumble.Audio.Core;

namespace RoninRumble.Ui;

public static class UiStyle
{
    // ART_STYLE 11: parchment text, a gold accent, and deep-teal panels framed in brass.
    public static readonly Color Text = new(0.96f, 0.92f, 0.84f);
    public static readonly Color MutedText = new(0.76f, 0.74f, 0.68f);
    public static readonly Color Accent = new(0.95f, 0.76f, 0.4f);
    public static readonly Color Brass = new(0.72f, 0.55f, 0.3f);
    public static readonly Color PanelFill = new(0.05f, 0.09f, 0.11f, 0.94f);
    public static readonly Color ButtonFill = new(0.08f, 0.13f, 0.15f);
    public static readonly Color ButtonHover = new(0.12f, 0.19f, 0.21f);

    /// <summary>Labels this size and up are titles and use the engraved display face (ART_STYLE section 11).</summary>
    public const int TitleSize = 28;

    private static Font? _display;

    public static Font Display => _display ??= GD.Load<Font>("res://assets/fonts/RoninDisplay.ttf");

    public static PanelContainer CreatePanel(Vector2 minimumSize)
    {
        var panel = new PanelContainer { CustomMinimumSize = minimumSize };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = PanelFill,
            BorderColor = Brass,
            BorderWidthLeft = 2,
            BorderWidthTop = 2,
            BorderWidthRight = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4,
            ShadowColor = new Color(0f, 0f, 0f, 0.55f),
            ShadowSize = 12
        });
        return panel;
    }

    public static Button CreateButton(string text)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(400, 52),
            FocusMode = Control.FocusModeEnum.All
        };
        button.AddThemeColorOverride("font_color", Text);
        button.AddThemeColorOverride("font_hover_color", Accent);
        button.AddThemeColorOverride("font_focus_color", Accent);
        button.AddThemeColorOverride("font_pressed_color", Accent);
        button.AddThemeStyleboxOverride("normal", CreateButtonStyle(ButtonFill, Brass));
        button.AddThemeStyleboxOverride("hover", CreateButtonStyle(ButtonHover, Accent));
        button.AddThemeStyleboxOverride("pressed", CreateButtonStyle(ButtonHover, Accent));
        button.AddThemeStyleboxOverride("focus", CreateButtonStyle(new Color(0f, 0f, 0f, 0f), Accent, 3));
        AddSounds(button);
        return button;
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
        var gradient = new Gradient { Colors = new[] { new Color(0f, 0f, 0f, 0f), new Color(0.02f, 0.04f, 0.05f, 0.78f) }, Offsets = new[] { 0.35f, 1f } };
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

        toggle.AddThemeStyleboxOverride("focus", CreateButtonStyle(new Color(0f, 0f, 0f, 0f), Text));
        AddSounds(toggle);
        return toggle;
    }

    /// <summary>A slider whose track and fill read on the dark panels (the default theme's track is near-invisible).</summary>
    public static HSlider CreateSlider(double min, double max, double step, double value)
    {
        var slider = new HSlider
        {
            MinValue = min, MaxValue = max, Step = step, Value = value,
            CustomMinimumSize = new Vector2(0, 28), FocusMode = Control.FocusModeEnum.All
        };
        slider.AddThemeStyleboxOverride("slider", Track(new Color(0.14f, 0.2f, 0.22f)));
        slider.AddThemeStyleboxOverride("grabber_area", Track(Brass));
        slider.AddThemeStyleboxOverride("grabber_area_highlight", Track(Accent));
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
        }

        return label;
    }

    public static ColorRect CreateDimmer()
    {
        var dimmer = new ColorRect
        {
            Color = new Color(0.02f, 0.035f, 0.045f, 0.82f),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        dimmer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return dimmer;
    }

    private static StyleBoxFlat CreateButtonStyle(Color background, Color border, int borderWidth = 2)
    {
        return new StyleBoxFlat
        {
            BgColor = background,
            BorderColor = border,
            BorderWidthLeft = borderWidth,
            BorderWidthTop = borderWidth,
            BorderWidthRight = borderWidth,
            BorderWidthBottom = borderWidth,
            CornerRadiusTopLeft = 3,
            CornerRadiusTopRight = 3,
            CornerRadiusBottomLeft = 3,
            CornerRadiusBottomRight = 3
        };
    }
}