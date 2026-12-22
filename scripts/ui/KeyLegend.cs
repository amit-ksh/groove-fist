using System;
using Godot;
using PulseRonin.Combos;
using PulseRonin.Gameplay.Core;

namespace PulseRonin.Ui;

public partial class KeyLegend : RichTextLabel
{
    public override void _Ready()
    {
        FitContent = true;
        ScrollActive = false;
        Clear();

        var keys = Enum.GetValues<GameKey>();
        for (var index = 0; index < keys.Length; index++)
        {
            if (index > 0)
            {
                AddText("    ");
            }

            var appearance = KeyPalette.Get(keys[index]);
            PushColor(new Color(appearance.Red, appearance.Green, appearance.Blue));
            PushFontSize((int)(GetThemeFontSize("normal_font_size") * appearance.SymbolScale));
            AddText(appearance.Symbol);
            Pop();
            Pop();
            AddText(" ");
            PushColor(new Color(0.97f, 0.94f, 0.97f));
            AddText(GetKeyLabel(keys[index]));
            Pop();
        }
    }

    /// <summary>The physical key label for the player's layout (e.g. J, or M on AZERTY), as the legend shows it.</summary>
    public static string GetKeyLabel(GameKey key)
    {
        if (DisplayServer.GetName() == "headless")
        {
            return key.ToString();
        }

        var action = key switch
        {
            GameKey.Up => new StringName("dir_up"),
            GameKey.Down => new StringName("dir_down"),
            GameKey.Left => new StringName("dir_left"),
            GameKey.Right => new StringName("dir_right"),
            GameKey.A => new StringName("act_a"),
            GameKey.B => new StringName("act_b"),
            GameKey.C => new StringName("act_c"),
            GameKey.D => new StringName("act_d"),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
        };

        foreach (var inputEvent in InputMap.ActionGetEvents(action))
        {
            if (inputEvent is InputEventKey keyEvent)
            {
                return DisplayServer.KeyboardGetLabelFromPhysical(keyEvent.PhysicalKeycode).ToString();
            }
        }

        return key.ToString();
    }
}