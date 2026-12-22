using System;
using Godot;
using RoninRumble.Audio.Core;

namespace RoninRumble.Audio;

/// <summary>Autoload for music: menu and game-over loops, layered run stems, stingers and the low-life heartbeat.</summary>
public partial class MusicDirector : Node
{
    private const float FadeSeconds = 0.8f;
    private const float CrossfadeSeconds = 2f;
    private const float SilentDb = -60f;
    private const float DuckDb = -6f;
    private const float DuckAttackSeconds = 0.08f;
    private const float DuckReleaseSeconds = 0.5f;
    private const float OverdriveCutoffHz = 900f;
    private const float OverdrivePitch = 0.95f;
    private const int BaseLayer = 0;
    private const int DriveLayer = 1;
    private const int PeakLayer = 2;
    private const string MusicFolder = "res://assets/audio/music/";
    private const string StingerFolder = "res://assets/audio/stingers/";

    private static readonly string[] StingerFiles =
        { "stinger_unlock", "stinger_milestone", "stinger_newhighscore", "stinger_warden" };

    private readonly AudioStream[] _stingers = new AudioStream[StingerFiles.Length];
    private readonly Tween?[] _layerTweens = new Tween?[6];
    private readonly float[] _layerDb = new float[6];
    private AudioStreamPlayer _menu = null!;
    private AudioStreamPlayer _gameOver = null!;
    private AudioStreamPlayer _runA = null!;
    private AudioStreamPlayer _runB = null!;
    private AudioStreamSynchronized _runAStream = null!;
    private AudioStreamSynchronized _runBStream = null!;
    private AudioStreamPlayer _stinger = null!;
    private AudioStreamPlayer _heartbeat = null!;
    private AudioEffectAmplify _duck = null!;
    private int _musicBus;
    private int _lowPassIndex;
    private Tween? _trackTween;
    private Tween? _duckTween;
    private Tween? _heartbeatTween;
    private MusicLayers _layers;
    private bool _inRun;

    public MusicLayers Layers => _layers;
    public AudioStreamPlayer RunA => _runA;
    public AudioStreamPlayer RunB => _runB;
    public AudioStreamPlayer Menu => _menu;
    public AudioStreamPlayer GameOverPlayer => _gameOver;
    public AudioStreamPlayer StingerPlayer => _stinger;
    public AudioStreamPlayer Heartbeat => _heartbeat;
    public float DuckVolumeDb => _duck.VolumeDb;
    public bool IsLowPassEnabled => AudioServer.IsBusEffectEnabled(_musicBus, _lowPassIndex);

    public float LayerVolumeDb(bool intense, int layer) => _layerDb[(intense ? 3 : 0) + layer];

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _musicBus = AudioServer.GetBusIndex("Music");
        _lowPassIndex = FindEffect<AudioEffectLowPassFilter>(_musicBus);
        ((AudioEffectLowPassFilter)AudioServer.GetBusEffect(_musicBus, _lowPassIndex)).CutoffHz = OverdriveCutoffHz;
        _duck = (AudioEffectAmplify)AudioServer.GetBusEffect(_musicBus, FindEffect<AudioEffectAmplify>(_musicBus));
        _menu = CreatePlayer("Menu", "Music", LoadLoop("mus_menu"));
        _gameOver = CreatePlayer("GameOver", "Music", LoadLoop("mus_gameover"));
        _runAStream = CreateStems("mus_run_a");
        _runBStream = CreateStems("mus_run_b");
        _runA = CreatePlayer("RunA", "Music", _runAStream);
        _runB = CreatePlayer("RunB", "Music", _runBStream);
        _stinger = CreatePlayer("Stinger", "Stingers", null);
        _heartbeat = CreatePlayer("Heartbeat", "SFX", GD.Load<AudioStream>("res://assets/audio/sfx/sfx_heartbeat_loop.wav"));
        for (var index = 0; index < _stingers.Length; index++)
        {
            _stingers[index] = GD.Load<AudioStream>($"{StingerFolder}{StingerFiles[index]}.ogg");
        }
    }

    public void PlayMenu()
    {
        _inRun = false;
        StopRunVoices();
        _gameOver.Stop();
        if (!_menu.Playing)
        {
            _menu.VolumeDb = 0f;
            _menu.Play();
        }
    }

    /// <summary>Starts the run music from the top with only the Base layer audible.</summary>
    public void StartRun()
    {
        _inRun = true;
        _menu.Stop();
        _gameOver.Stop();
        StopRunVoices();
        _layers = MusicMix.For(0d, RoninRumble.Gameplay.Core.RunState.StartingLives, false);
        for (var layer = 0; layer < 3; layer++)
        {
            SetLayer(false, layer, layer == BaseLayer ? 0f : SilentDb, 0f);
            SetLayer(true, layer, layer == BaseLayer ? 0f : SilentDb, 0f);
        }

        _runA.VolumeDb = 0f;
        _runA.Play();
    }

    public void SetState(double intensity, int lives, bool overdrive)
    {
        if (!_inRun)
        {
            return;
        }

        var next = MusicMix.For(intensity, lives, overdrive);
        if (next.IntenseTrack != _layers.IntenseTrack)
        {
            Crossfade(next.IntenseTrack ? _runA : _runB, next.IntenseTrack ? _runB : _runA);
        }

        for (var layer = DriveLayer; layer <= PeakLayer; layer++)
        {
            var on = layer == DriveLayer ? next.Drive : next.Peak;
            SetLayer(false, layer, on ? 0f : SilentDb, FadeSeconds);
            SetLayer(true, layer, on ? 0f : SilentDb, FadeSeconds);
        }

        if (next.Heartbeat != _layers.Heartbeat)
        {
            FadeHeartbeat(next.Heartbeat);
        }

        AudioServer.SetBusEffectEnabled(_musicBus, _lowPassIndex, overdrive);
        _runA.PitchScale = _runB.PitchScale = overdrive ? OverdrivePitch : 1f;
        _layers = next;
    }

    public void PlayGameOver()
    {
        _inRun = false;
        StopRunVoices();
        _gameOver.VolumeDb = 0f;
        _gameOver.Play();
    }

    public void PlayStinger(Stinger stinger)
    {
        _stinger.Stream = _stingers[(int)stinger];
        _stinger.Play();
        var hold = Math.Max(0d, _stinger.Stream.GetLength() - DuckAttackSeconds - DuckReleaseSeconds);
        _duckTween?.Kill();
        _duckTween = CreateTween();
        _duckTween.TweenProperty(_duck, "volume_db", DuckDb, DuckAttackSeconds);
        _duckTween.TweenInterval(hold);
        _duckTween.TweenProperty(_duck, "volume_db", 0f, DuckReleaseSeconds);
    }

    private void StopRunVoices()
    {
        _trackTween?.Kill();
        _heartbeatTween?.Kill();
        _runA.Stop();
        _runB.Stop();
        _heartbeat.Stop();
        AudioServer.SetBusEffectEnabled(_musicBus, _lowPassIndex, false);
        _runA.PitchScale = _runB.PitchScale = 1f;
        _layers = default;
    }

    private void Crossfade(AudioStreamPlayer from, AudioStreamPlayer to)
    {
        _trackTween?.Kill();
        to.VolumeDb = SilentDb;
        to.Play();
        _trackTween = CreateTween().SetParallel();
        _trackTween.TweenProperty(to, "volume_db", 0f, CrossfadeSeconds);
        _trackTween.TweenProperty(from, "volume_db", SilentDb, CrossfadeSeconds);
        _trackTween.Chain().TweenCallback(Callable.From(from.Stop));
    }

    private void FadeHeartbeat(bool on)
    {
        _heartbeatTween?.Kill();
        if (on && !_heartbeat.Playing)
        {
            _heartbeat.VolumeDb = SilentDb;
            _heartbeat.Play();
        }

        _heartbeatTween = CreateTween();
        _heartbeatTween.TweenProperty(_heartbeat, "volume_db", on ? 0f : SilentDb, FadeSeconds);
        if (!on)
        {
            _heartbeatTween.TweenCallback(Callable.From(_heartbeat.Stop));
        }
    }

    private void SetLayer(bool intense, int layer, float targetDb, float seconds)
    {
        var slot = (intense ? 3 : 0) + layer;
        var stream = intense ? _runBStream : _runAStream;
        _layerTweens[slot]?.Kill();
        if (seconds <= 0f || Mathf.IsEqualApprox(_layerDb[slot], targetDb))
        {
            _layerDb[slot] = targetDb;
            stream.SetSyncStreamVolume(layer, targetDb);
            return;
        }

        _layerTweens[slot] = CreateTween();
        _layerTweens[slot]!.TweenMethod(
            Callable.From<float>(db =>
            {
                _layerDb[slot] = db;
                stream.SetSyncStreamVolume(layer, db);
            }),
            _layerDb[slot],
            targetDb,
            seconds);
    }

    private AudioStreamPlayer CreatePlayer(string name, string bus, AudioStream? stream)
    {
        var player = new AudioStreamPlayer { Name = name, Bus = bus, Stream = stream };
        AddChild(player);
        return player;
    }

    private static AudioStreamSynchronized CreateStems(string prefix)
    {
        var stems = new AudioStreamSynchronized { StreamCount = 3 };
        string[] names = { "base", "drive", "peak" };
        for (var layer = 0; layer < names.Length; layer++)
        {
            stems.SetSyncStream(layer, LoadLoop($"{prefix}_{names[layer]}"));
        }

        return stems;
    }

    private static AudioStream LoadLoop(string name)
    {
        var stream = GD.Load<AudioStreamOggVorbis>($"{MusicFolder}{name}.ogg");
        stream.Loop = true;
        return stream;
    }

    private static int FindEffect<T>(int bus) where T : AudioEffect
    {
        for (var index = 0; index < AudioServer.GetBusEffectCount(bus); index++)
        {
            if (AudioServer.GetBusEffect(bus, index) is T)
            {
                return index;
            }
        }

        throw new InvalidOperationException($"The {AudioServer.GetBusName(bus)} bus needs an {typeof(T).Name}.");
    }
}
