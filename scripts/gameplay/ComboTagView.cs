using System;
using System.Collections.Generic;
using Godot;
using GrooveFist.Combos;
using GrooveFist.Gameplay.Core;

namespace GrooveFist.Gameplay;

public partial class ComboTagView : Node3D
{
    // Wider than the "+" spacing inside a chord, so separate presses never read as one chord.
    private const float ElementGap = 0.55f;
    private const float PhaseGap = 0.9f;
    // Keys of one chord sit far enough apart for a full-size "+" between them, so "press together" reads at a glance.
    private const float KeyGap = 1.45f;
    private const double ShakeDurationSeconds = 0.3;
    private const double BlinkSeconds = 0.15;
    private const float ShakeAmplitude = 0.24f;
    private const float ShakeFrequency = 75f;
    private const float FramePaddingX = 0.5f;
    private const float FrameHeight = 1.25f;
    private const float IconGap = 0.62f;
    private const float RowGap = 1.05f;
    private const int StackedPhases = 3;
    // Only the target shows a tag (Step 21), so it can be large.
    private const float TargetedScale = 1.6f;
    private const float RowHeight = 1.1f;

    private static readonly Color ReverseColor = new("ff3b5c");
    private static readonly Color MirrorColor = new("a626ff");
    private static readonly Color DecoyColor = new(0.6f, 0.62f, 0.68f);
    private static readonly Color ContrastBorder = new(0.96f, 0.94f, 1f, 0.9f);
    private static readonly Color ContrastFill = new(0.02f, 0.015f, 0.04f, 0.92f);
    private Shader? _frameShader;

    private readonly List<PipView> _pips = new();
    private Node3D _pipRoot = null!;
    private Vector3 _restPosition;
    private Vector3 _layoutOffset;
    private float _rowWidth;
    private int _rows = 1;
    private Vector3 _scenePosition;
    private double _shakeElapsed;
    private bool _isShaking;
    private bool _isTargeted;
    private bool _isWrong;
    private bool _isDecoy;
    private float _glyphScale = 1f;
    private bool _highContrast;
    private GrooveFist.Core.SettingsService _settings = null!;
    private int _currentPhaseIndex;
    private int _currentElementIndex;
    private int _mashCount;

    public event Action<Label3D>? GlyphCleared;
    public event Action? Fumbled;

    public override void _Ready()
    {
        _restPosition = _scenePosition = Position;
        _pipRoot = new Node3D { Name = "Pips" };
        AddChild(_pipRoot);
        // Only the targeted enemy shows its tag (BUILD_PLAN Step 21); attire colour names everyone else's first key.
        Visible = false;
        _settings = GetNode<GrooveFist.Core.SettingsService>("/root/Settings");
        _settings.Changed += ApplySettings;
        ApplySettings(_settings.CurrentSettings);
    }

    public override void _ExitTree() => _settings.Changed -= ApplySettings;

    /// <summary>GDD 14: glyph size applies at once; high contrast applies from the next combo bound.</summary>
    private void ApplySettings(GrooveFist.Core.GameSettings settings)
    {
        _glyphScale = (float)settings.GlyphScale;
        _highContrast = settings.HighContrast;
        UpdateStyle();
    }

    public override void _Process(double delta)
    {
        if (!_isShaking)
        {
            return;
        }

        // Blink from the time already shown, so the first frame after a mistake is always red, however long it is.
        var shown = _shakeElapsed;
        _shakeElapsed += delta;
        if (_shakeElapsed >= ShakeDurationSeconds)
        {
            _isShaking = false;
            _isWrong = false;
            Visible = _isTargeted;
            Position = _restPosition + _layoutOffset;
            UpdateStyle();
            return;
        }

        // Two red blinks over the reset tag.
        var lit = shown % BlinkSeconds < BlinkSeconds * 0.66;
        if (lit != _isWrong)
        {
            _isWrong = lit;
            UpdateStyle();
        }

        var progress = (float)(_shakeElapsed / ShakeDurationSeconds);
        var offset = MathF.Sin((float)_shakeElapsed * ShakeFrequency) * ShakeAmplitude * (1f - progress);
        Position = _restPosition + _layoutOffset + new Vector3(offset, 0f, 0f);
    }

    public void Bind(Combo combo)
    {
        ArgumentNullException.ThrowIfNull(combo);
        ClearPips();
        _currentPhaseIndex = 0;
        _currentElementIndex = 0;
        _mashCount = 0;
        _isWrong = false;
        _isShaking = false;
        Visible = _isTargeted;
        _isDecoy = combo.IsDecoy;
        Position = _restPosition + _layoutOffset;

        // Show the combo as written. Reverse and Mirror ask the player to transform it, so each pip
        // records the input position (expected element index) it answers, not where it is drawn.
        var phases = combo.Phases;
        var reverse = (combo.Modifier & ComboModifier.Reverse) != 0;
        // Up to two phases share one row; three or more (the Warden) stack a row per phase, first on top,
        // so a boss tag stays narrow instead of spanning the arena.
        var stacked = phases.Count >= StackedPhases;
        var rows = stacked ? phases.Count : 1;
        var totalWidth = 0f;
        for (var phaseIndex = 0; phaseIndex < phases.Count; phaseIndex++)
        {
            var width = GetPhaseWidth(phases[phaseIndex]);
            totalWidth = stacked ? Math.Max(totalWidth, width) : totalWidth + width;
        }

        if (!stacked)
        {
            totalWidth += PhaseGap * Math.Max(phases.Count - 1, 0);
        }

        var cursor = -totalWidth * 0.5f;
        for (var phaseIndex = 0; phaseIndex < phases.Count; phaseIndex++)
        {
            var phase = phases[phaseIndex];
            var phaseWidth = GetPhaseWidth(phase);
            var phaseCursor = stacked ? -phaseWidth * 0.5f : cursor;
            var rowHeight = stacked ? (rows - 1 - phaseIndex) * RowGap : 0f;
            for (var elementIndex = 0; elementIndex < phase.Elements.Count; elementIndex++)
            {
                var element = phase.Elements[elementIndex];
                var elementWidth = GetElementWidth(element);
                var center = phaseCursor + elementWidth * 0.5f;
                var expectedIndex = reverse ? phase.Elements.Count - 1 - elementIndex : elementIndex;
                var pip = CreatePip(element, phaseIndex, expectedIndex, center);
                pip.Group.Position = new Vector3(center, rowHeight, 0f);
                _pips.Add(pip);
                phaseCursor += elementWidth + ElementGap;
            }

            cursor += phaseWidth + PhaseGap;
        }

        _rowWidth = totalWidth + (combo.Modifier != ComboModifier.None || combo.IsDecoy || _highContrast ? FramePaddingX * 2f + IconGap : 0f);
        _rows = rows;
        _pipRoot.Position = Vector3.Zero;
        AddModifierMarks(combo, totalWidth, rows);
        UpdateStyle();
    }

    /// <summary>Reverse: red frame and ↺. Mirror: purple frame and ⇄. Decoy: ✕. Icons keep it colour-blind safe.</summary>
    private void AddModifierMarks(Combo combo, float rowWidth, int rows)
    {
        var reverse = (combo.Modifier & ComboModifier.Reverse) != 0;
        var mirror = (combo.Modifier & ComboModifier.Mirror) != 0;
        var icons = (reverse ? "↺" : string.Empty) + (mirror ? "⇄" : string.Empty) + (combo.IsDecoy ? "✕" : string.Empty);
        if (icons.Length == 0 && !_highContrast)
        {
            return;
        }

        // High contrast: every tag sits on a near-opaque plate; plain tags get a dark border.
        var color = combo.IsDecoy ? DecoyColor : reverse ? ReverseColor : mirror ? MirrorColor : ContrastBorder;
        var iconWidth = IconGap * icons.Length;
        var width = rowWidth + iconWidth + FramePaddingX * 2f;
        var left = -rowWidth * 0.5f - iconWidth - FramePaddingX;
        _frameShader ??= GD.Load<Shader>("res://assets/shaders/tag_frame.gdshader");
        var frameMaterial = new ShaderMaterial { Shader = _frameShader, RenderPriority = -1 };
        frameMaterial.SetShaderParameter("color", color);
        if (_highContrast)
        {
            frameMaterial.SetShaderParameter("fill", ContrastFill);
        }
        var height = FrameHeight + (rows - 1) * RowGap;
        var middle = (rows - 1) * RowGap * 0.5f;
        frameMaterial.SetShaderParameter("size", new Vector2(width, height));
        _pipRoot.AddChild(new MeshInstance3D
        {
            Name = "ModifierFrame",
            Mesh = new QuadMesh { Size = new Vector2(width, height) },
            MaterialOverride = frameMaterial,
            Position = new Vector3(left + width * 0.5f, middle + 0.05f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        for (var index = 0; index < icons.Length; index++)
        {
            var icon = CreateLabel(icons[index].ToString(), 64);
            icon.Name = "ModifierIcon";
            icon.Modulate = icons[index] == '⇄' ? MirrorColor : icons[index] == '↺' ? ReverseColor : DecoyColor;
            icon.Position = new Vector3(left + FramePaddingX * 0.6f + IconGap * (index + 0.5f), middle, 0f);
            _pipRoot.AddChild(icon);
        }
    }

    /// <summary>Approximate size in world units (before the layout offset), for screen-space layout.</summary>
    public float WorldWidth => _rowWidth * _pipRoot.Scale.X;

    public float WorldHeight => _rows * RowHeight * _pipRoot.Scale.Y;

    /// <summary>Anchor of the tag without any layout shift, in world space.</summary>
    public Vector3 AnchorPosition => GetParentNode3D().GlobalTransform * _restPosition;

    public bool IsTargeted => _isTargeted;

    /// <summary>World-space shift chosen by the tag layout pass.</summary>
    public void SetLayoutOffset(Vector3 worldOffset)
    {
        _layoutOffset = worldOffset;
        if (!_isShaking)
        {
            Position = _restPosition + _layoutOffset;
        }
    }

    /// <summary>Keeps the tag above tall models; never lower than its scene height.</summary>
    public void SetMinimumHeight(float height)
    {
        _restPosition = _scenePosition with { Y = Math.Max(_scenePosition.Y, height) };
        Position = _restPosition + _layoutOffset;
    }

    public void SetTargeted(bool isTargeted)
    {
        _isTargeted = isTargeted;
        // A tag still blinking a mistake stays up until the blink ends, even when the target moves on.
        Visible = isTargeted || _isShaking;
        UpdateStyle();
    }

    public void ShowProgress(int phaseIndex, int elementIndex, int mashCount)
    {
        foreach (var pip in _pips)
        {
            var wasPending = pip.PhaseIndex > _currentPhaseIndex ||
                             pip.PhaseIndex == _currentPhaseIndex && pip.ElementIndex >= _currentElementIndex;
            var cleared = pip.PhaseIndex < phaseIndex || pip.PhaseIndex == phaseIndex && pip.ElementIndex < elementIndex;
            var mashPress = pip.PhaseIndex == phaseIndex && pip.ElementIndex == elementIndex && mashCount > _mashCount;
            if (wasPending && (cleared || mashPress))
            {
                foreach (var symbol in pip.Symbols)
                {
                    GlyphCleared?.Invoke(symbol);
                }
            }
        }

        _currentPhaseIndex = phaseIndex;
        _currentElementIndex = elementIndex;
        _mashCount = mashCount;
        _isWrong = false;
        _isShaking = false;
        Visible = _isTargeted;
        Position = _restPosition + _layoutOffset;
        UpdateStyle();
    }

    public void ShowWrong(int phaseIndex, int elementIndex)
    {
        _currentPhaseIndex = phaseIndex;
        _currentElementIndex = elementIndex;
        _mashCount = 0;
        _isWrong = true;
        _isShaking = true;
        _shakeElapsed = 0d;
        Visible = true;
        UpdateStyle();
        Fumbled?.Invoke();
    }

    private void ClearPips()
    {
        _pips.Clear();
        while (_pipRoot.GetChildCount() > 0)
        {
            var child = _pipRoot.GetChild(0);
            _pipRoot.RemoveChild(child);
            child.QueueFree();
        }
    }

    private PipView CreatePip(ComboElement element, int phaseIndex, int elementIndex, float center)
    {
        var keys = GetKeys(element);
        var group = new Node3D
        {
            Name = $"Phase{phaseIndex + 1}Element{elementIndex + 1}",
            Position = new Vector3(center, 0f, 0f)
        };
        _pipRoot.AddChild(group);

        var symbols = new Label3D[keys.Length];
        var start = -(keys.Length - 1) * KeyGap * 0.5f;
        for (var keyIndex = 0; keyIndex < keys.Length; keyIndex++)
        {
            var appearance = KeyPalette.Get(keys[keyIndex]);
            var symbol = CreateLabel(appearance.Symbol, 72);
            symbol.Position = new Vector3(start + keyIndex * KeyGap, 0f, 0f);
            if (element is Hold)
            {
                symbol.Scale = new Vector3(1.45f, 1f, 1f);
            }

            group.AddChild(symbol);
            symbols[keyIndex] = symbol;
        }

        var connectors = new Label3D[element is Chord ? keys.Length - 1 : 0];
        for (var keyIndex = 0; keyIndex < connectors.Length; keyIndex++)
        {
            var connector = CreateLabel("+", 104);
            connector.Position = new Vector3(start + keyIndex * KeyGap + KeyGap * 0.5f, 0f, 0f);
            group.AddChild(connector);
            connectors[keyIndex] = connector;
        }

        Label3D? badge = null;
        if (element is Mash mash)
        {
            badge = CreateLabel($"×{mash.Count}", 30);
            badge.Position = new Vector3(0f, -0.3f, 0f);
            badge.Modulate = new Color(1f, 0.91f, 0.94f);
            group.AddChild(badge);
        }

        return new PipView(element, phaseIndex, elementIndex, keys, symbols, connectors, badge, group);
    }

    private static Label3D CreateLabel(string text, int fontSize) => new()
    {
        Text = text,
        FontSize = fontSize,
        PixelSize = 0.015f,
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
        NoDepthTest = true,
        HorizontalAlignment = HorizontalAlignment.Center,
        OutlineSize = 8,
        OutlineModulate = new Color(0.09f, 0.045f, 0.075f, 1f)
    };

    private void UpdateStyle()
    {
        _pipRoot.Scale = Vector3.One * ((_isTargeted ? TargetedScale : 1f) * _glyphScale);
        for (var pipIndex = 0; pipIndex < _pips.Count; pipIndex++)
        {
            var pip = _pips[pipIndex];
            var completed = pip.PhaseIndex < _currentPhaseIndex ||
                            pip.PhaseIndex == _currentPhaseIndex && pip.ElementIndex < _currentElementIndex;
            var active = pip.PhaseIndex == _currentPhaseIndex && pip.ElementIndex == _currentElementIndex;
            var alpha = completed ? 0.35f : active || _isTargeted ? 1f : 0.68f;
            for (var keyIndex = 0; keyIndex < pip.Symbols.Length; keyIndex++)
            {
                var appearance = KeyPalette.Get(pip.Keys[keyIndex]);
                var color = _isWrong
                    ? new Color(1f, 0.17f, 0.28f, alpha)
                    : _isDecoy
                        ? new Color(DecoyColor, alpha)
                        : new Color(appearance.Red, appearance.Green, appearance.Blue, alpha);
                pip.Symbols[keyIndex].Modulate = color;
                pip.Symbols[keyIndex].OutlineSize = (_isTargeted ? 12 : 8) + (_highContrast ? 6 : 0);
                // GDD 6: the targeted tag is always drawn on top of the others.
                pip.Symbols[keyIndex].RenderPriority = _isTargeted ? 3 : 0;
                pip.Symbols[keyIndex].OutlineModulate = _isTargeted
                    ? new Color(0.25f, 0.045f, 0.13f, 1f)
                    : new Color(0.09f, 0.045f, 0.075f, 1f);
                var size = completed ? 0.68f : active ? 1.08f : 1f;
                if (pip.Element is Hold)
                {
                    size *= 1.45f;
                }

                pip.Symbols[keyIndex].Scale = new Vector3(size, completed ? 0.68f : 1f, 1f);
            }

            foreach (var connector in pip.Connectors)
            {
                connector.Modulate = _isWrong ? new Color(1f, 0.17f, 0.28f, alpha) : new Color(1f, 0.95f, 0.98f, alpha);
                connector.OutlineSize = pip.Symbols[0].OutlineSize;
                connector.OutlineModulate = pip.Symbols[0].OutlineModulate;
                connector.RenderPriority = pip.Symbols[0].RenderPriority;
                connector.Scale = Vector3.One * (completed ? 0.68f : 1f);
            }

            if (pip.Badge is not null)
            {
                var mash = (Mash)pip.Element;
                var remaining = Math.Max(mash.Count - _mashCount, 0);
                pip.Badge.Text = completed ? "×0" : active && _mashCount > 0 ? $"×{remaining}" : $"×{mash.Count}";
                pip.Badge.Modulate = _isWrong
                    ? new Color(1f, 0.17f, 0.28f)
                    : new Color(1f, 0.91f, 0.94f, completed ? 0.35f : 1f);
            }
        }
    }

    private static float GetPhaseWidth(ComboPhase phase)
    {
        var width = 0f;
        for (var index = 0; index < phase.Elements.Count; index++)
        {
            width += GetElementWidth(phase.Elements[index]);
        }

        return width + ElementGap * Math.Max(phase.Elements.Count - 1, 0);
    }

    private static float GetElementWidth(ComboElement element) => element switch
    {
        Chord chord => chord.Keys.Count * 0.55f + Math.Max(chord.Keys.Count - 1, 0) * KeyGap,
        Hold => 0.9f,
        Mash => 0.76f,
        _ => 0.68f
    };

    private static GameKey[] GetKeys(ComboElement element) => element switch
    {
        Tap tap => new[] { tap.Key },
        Chord chord => CopyKeys(chord.Keys),
        Hold hold => new[] { hold.Key },
        Mash mash => new[] { mash.Key },
        _ => throw new NotSupportedException($"Unsupported combo element type: {element.GetType().Name}.")
    };

    private static GameKey[] CopyKeys(IReadOnlyList<GameKey> keys)
    {
        var copy = new GameKey[keys.Count];
        for (var index = 0; index < keys.Count; index++)
        {
            copy[index] = keys[index];
        }

        return copy;
    }

    private sealed class PipView(
        ComboElement element,
        int phaseIndex,
        int elementIndex,
        GameKey[] keys,
        Label3D[] symbols,
        Label3D[] connectors,
        Label3D? badge,
        Node3D group)
    {
        public Node3D Group { get; } = group;
        public ComboElement Element { get; } = element;
        public int PhaseIndex { get; } = phaseIndex;
        public int ElementIndex { get; } = elementIndex;
        public GameKey[] Keys { get; } = keys;
        public Label3D[] Symbols { get; } = symbols;
        public Label3D[] Connectors { get; } = connectors;
        public Label3D? Badge { get; } = badge;
    }
}