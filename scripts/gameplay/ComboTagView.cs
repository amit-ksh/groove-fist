using System;
using System.Collections.Generic;
using Godot;
using PulseRonin.Combos;
using PulseRonin.Gameplay.Core;

namespace PulseRonin.Gameplay;

public partial class ComboTagView : Node3D
{
    private const float ElementGap = 0.28f;
    private const float PhaseGap = 0.9f;
    private const float KeyGap = 0.9f;
    private const double ShakeDurationSeconds = 0.18;
    private const float ShakeAmplitude = 0.24f;
    private const float ShakeFrequency = 75f;
    private const float FramePaddingX = 0.5f;
    private const float FrameHeight = 1.25f;
    private const float IconGap = 0.62f;
    private const float RowGap = 1.05f;
    private const int StackedPhases = 3;

    private static readonly Color ReverseColor = new("ff3b5c");
    private static readonly Color MirrorColor = new("a626ff");
    private static readonly Color DecoyColor = new(0.6f, 0.62f, 0.68f);
    private static Shader? _frameShader;

    private readonly List<PipView> _pips = new();
    private Node3D _pipRoot = null!;
    private Vector3 _restPosition;
    private Vector3 _scenePosition;
    private double _shakeElapsed;
    private bool _isShaking;
    private bool _isTargeted;
    private bool _isWrong;
    private bool _isDecoy;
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
        UpdateStyle();
    }

    public override void _Process(double delta)
    {
        if (!_isShaking)
        {
            return;
        }

        _shakeElapsed += delta;
        if (_shakeElapsed >= ShakeDurationSeconds)
        {
            _isShaking = false;
            _isWrong = false;
            Position = _restPosition;
            UpdateStyle();
            return;
        }

        var progress = (float)(_shakeElapsed / ShakeDurationSeconds);
        var offset = MathF.Sin((float)_shakeElapsed * ShakeFrequency) * ShakeAmplitude * (1f - progress);
        Position = _restPosition + new Vector3(offset, 0f, 0f);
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
        _isDecoy = combo.IsDecoy;
        Position = _restPosition;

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

        AddModifierMarks(combo, totalWidth, rows);
        UpdateStyle();
    }

    /// <summary>Reverse: red frame and ↺. Mirror: purple frame and ⇄. Decoy: ✕. Icons keep it colour-blind safe.</summary>
    private void AddModifierMarks(Combo combo, float rowWidth, int rows)
    {
        var reverse = (combo.Modifier & ComboModifier.Reverse) != 0;
        var mirror = (combo.Modifier & ComboModifier.Mirror) != 0;
        var icons = (reverse ? "↺" : string.Empty) + (mirror ? "⇄" : string.Empty) + (combo.IsDecoy ? "✕" : string.Empty);
        if (icons.Length == 0)
        {
            return;
        }

        var color = combo.IsDecoy ? DecoyColor : reverse ? ReverseColor : MirrorColor;
        var iconWidth = IconGap * icons.Length;
        var width = rowWidth + iconWidth + FramePaddingX * 2f;
        var left = -rowWidth * 0.5f - iconWidth - FramePaddingX;
        _frameShader ??= GD.Load<Shader>("res://assets/shaders/tag_frame.gdshader");
        var frameMaterial = new ShaderMaterial { Shader = _frameShader, RenderPriority = -1 };
        frameMaterial.SetShaderParameter("color", color);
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

    /// <summary>Keeps the tag above tall models; never lower than its scene height.</summary>
    public void SetMinimumHeight(float height)
    {
        _restPosition = _scenePosition with { Y = Math.Max(_scenePosition.Y, height) };
        Position = _restPosition;
    }

    public void SetTargeted(bool isTargeted)
    {
        _isTargeted = isTargeted;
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
        Position = _restPosition;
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
            var symbol = CreateLabel(appearance.Symbol, (int)(72 * appearance.SymbolScale));
            symbol.Position = new Vector3(start + keyIndex * KeyGap, 0f, 0f);
            if (element is Hold)
            {
                symbol.Scale = new Vector3(1.45f, 1f, 1f);
            }

            group.AddChild(symbol);
            symbols[keyIndex] = symbol;
        }

        if (element is Chord)
        {
            for (var keyIndex = 0; keyIndex < keys.Length - 1; keyIndex++)
            {
                var connector = CreateLabel("+", 24);
                connector.Modulate = new Color(1f, 0.89f, 0.91f);
                connector.Position = new Vector3(start + keyIndex * KeyGap + KeyGap * 0.5f, 0f, 0f);
                group.AddChild(connector);
            }
        }

        Label3D? badge = null;
        if (element is Mash mash)
        {
            badge = CreateLabel($"×{mash.Count}", 30);
            badge.Position = new Vector3(0f, -0.3f, 0f);
            badge.Modulate = new Color(1f, 0.91f, 0.94f);
            group.AddChild(badge);
        }

        return new PipView(element, phaseIndex, elementIndex, keys, symbols, badge, group);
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
        _pipRoot.Scale = _isTargeted ? new Vector3(1.15f, 1.15f, 1.15f) : Vector3.One;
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
                pip.Symbols[keyIndex].OutlineSize = _isTargeted ? 12 : 8;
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
        Label3D? badge,
        Node3D group)
    {
        public Node3D Group { get; } = group;
        public ComboElement Element { get; } = element;
        public int PhaseIndex { get; } = phaseIndex;
        public int ElementIndex { get; } = elementIndex;
        public GameKey[] Keys { get; } = keys;
        public Label3D[] Symbols { get; } = symbols;
        public Label3D? Badge { get; } = badge;
    }
}