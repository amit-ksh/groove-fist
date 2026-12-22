using System;
using Godot;
using RoninRumble.Audio.Core;

namespace RoninRumble.Audio;

/// <summary>Autoload that plays one-shot effects from a fixed voice pool on the SFX and UI buses.</summary>
public partial class SfxPlayer : Node
{
    private const int GameVoices = 16;
    private const int UiVoices = 4;
    private const string SfxFolder = "res://assets/audio/sfx/";

    private static readonly string[] Files =
    {
        "sfx_key_correct", "sfx_key_wrong", "sfx_slash_light", "sfx_slash_heavy", "sfx_enemy_pop",
        "sfx_chord_spin", "sfx_hit_taken", "sfx_overdrive_on", "sfx_ui_move",
        "sfx_ui_select", "sfx_ui_back", "sfx_countdown"
    };

    private readonly AudioStream[] _streams = new AudioStream[Files.Length];
    private readonly Voice[] _game = new Voice[GameVoices];
    private readonly Voice[] _ui = new Voice[UiVoices];
    private readonly RandomNumberGenerator _random = new();
    private ulong _sequence;

    public static SfxPlayer? Instance { get; private set; }

    public override void _EnterTree() => Instance = this;

    public override void _ExitTree()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public override void _Ready()
    {
        if (Files.Length != Enum.GetValues<SfxId>().Length)
        {
            throw new InvalidOperationException("Every SfxId needs exactly one file.");
        }

        ProcessMode = ProcessModeEnum.Always;
        _random.Randomize();
        for (var index = 0; index < Files.Length; index++)
        {
            _streams[index] = GD.Load<AudioStream>($"{SfxFolder}{Files[index]}.wav");
        }

        CreateVoices(_game, "SFX");
        CreateVoices(_ui, "UI");
    }

    /// <summary>Plays an effect. Pitch multiplies the jittered (±5%) pitch when <paramref name="jitter"/> is set.</summary>
    public void Play(SfxId id, double pitch = 1d, bool jitter = false)
    {
        var voices = SoundRules.IsUi(id) ? _ui : _game;
        var now = Time.GetTicksUsec();
        ref var voice = ref voices[PickVoice(voices, id, now)];
        var stream = _streams[(int)id];
        var scale = jitter ? pitch * SoundRules.Jitter(_random.Randf()) : pitch;
        voice.Id = id;
        voice.Order = ++_sequence;
        voice.EndsAtUsec = now + (ulong)(stream.GetLength() / scale * 1_000_000d);
        voice.Player.Stream = stream;
        voice.Player.PitchScale = (float)scale;
        voice.Player.Play();
        Played?.Invoke(id);
    }

    /// <summary>Raised for every effect played; scene checks count these instead of racing short sounds.</summary>
    public event Action<SfxId>? Played;

    /// <summary>Number of voices still sounding <paramref name="id"/>. Used by scene checks.</summary>
    public int CountPlaying(SfxId id)
    {
        var voices = SoundRules.IsUi(id) ? _ui : _game;
        var now = Time.GetTicksUsec();
        var count = 0;
        foreach (var voice in voices)
        {
            if (voice.Id == id && voice.IsBusy(now))
            {
                count++;
            }
        }

        return count;
    }

    private static int PickVoice(Voice[] voices, SfxId id, ulong now)
    {
        // Steal this effect's oldest voice at its polyphony cap, else use a free voice, else the oldest voice.
        // Busy means "within the sound's length", not the engine's playback state, which headless drivers end early.
        var sameCount = 0;
        var oldestSame = -1;
        var free = -1;
        var oldest = 0;
        for (var index = 0; index < voices.Length; index++)
        {
            var voice = voices[index];
            if (!voice.IsBusy(now))
            {
                free = free < 0 ? index : free;
                continue;
            }

            if (voice.Order < voices[oldest].Order || !voices[oldest].IsBusy(now))
            {
                oldest = index;
            }

            if (voice.Id == id)
            {
                sameCount++;
                if (oldestSame < 0 || voice.Order < voices[oldestSame].Order)
                {
                    oldestSame = index;
                }
            }
        }

        if (sameCount >= SoundRules.MaxVoices(id))
        {
            return oldestSame;
        }

        return free >= 0 ? free : oldest;
    }

    private void CreateVoices(Voice[] voices, string bus)
    {
        for (var index = 0; index < voices.Length; index++)
        {
            var player = new AudioStreamPlayer { Name = $"{bus}Voice{index}", Bus = bus };
            AddChild(player);
            voices[index] = new Voice { Player = player };
        }
    }

    private struct Voice
    {
        public AudioStreamPlayer Player;
        public SfxId Id;
        public ulong Order;
        public ulong EndsAtUsec;

        public readonly bool IsBusy(ulong now) => now < EndsAtUsec;
    }
}
