using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Audio;
using RoninRumble.Audio.Core;
using RoninRumble.Combos;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Inputs;

namespace RoninRumble.Tests;

public partial class AudioTest : Node
{
    private MusicDirector _music = null!;
    private SfxPlayer _sfx = null!;
    private AudioEffectCapture _capture = null!;
    private ulong _lastFrameUsec;

    public override async void _Ready()
    {
        try
        {
            ProcessMode = ProcessModeEnum.Always;
            _music = GetNode<MusicDirector>("/root/MusicDirector");
            _sfx = GetNode<SfxPlayer>("/root/SfxPlayer");
            AttachMeter();
            await CheckMenu();
            await CheckRun();
            GD.Print("PASS: menu music, layered run music, stingers, ducking, heartbeat, overdrive filter, sfx and game over.");
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    /// <summary>
    /// Audio mixes in real time, but --fixed-fps advances game time 1/60 s per frame however fast frames run
    /// (Engine.MaxFps is ignored in that mode). Holding each frame to 1/60 s keeps the two clocks aligned.
    /// </summary>
    public override void _Process(double delta)
    {
        const ulong frameUsec = 16_667;
        var target = _lastFrameUsec + frameUsec;
        var now = Time.GetTicksUsec();
        if (_lastFrameUsec != 0 && now < target)
        {
            OS.DelayUsec((int)(target - now));
        }

        _lastFrameUsec = Time.GetTicksUsec();
    }

    private void AttachMeter()
    {
        _capture = new AudioEffectCapture { BufferLength = 0.5f };
        AudioServer.AddBusEffect(AudioServer.GetBusIndex("Music"), _capture);
    }

    private async Task CheckMenu()
    {
        var main = GD.Load<PackedScene>("res://scenes/main/Main.tscn").Instantiate();
        AddChild(main);
        await Wait(0.6);
        Check(_music.Menu.Playing && !_music.RunA.Playing, "Main menu must play the menu loop only.");
        Check(await Energy(0.4) > 0.01f, "Menu music is silent on the Music bus.");
        main.QueueFree();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task CheckRun()
    {
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        spawner.Seed = 3;
        game.ProcessMode = ProcessModeEnum.Pausable;
        AddChild(game);
        var run = GetNode<GameState>("/root/GameState").CurrentRun;
        var director = game.GetNode<DifficultyDirector>("DifficultyDirector");
        await Wait(0.3);
        Check(_music.RunA.Playing && !_music.Menu.Playing, "Run music did not replace the menu loop.");
        Check(_music.LayerVolumeDb(false, 0) == 0f && _music.LayerVolumeDb(false, 1) <= -59f &&
              _music.LayerVolumeDb(false, 2) <= -59f, "The opening must play the Base layer only.");

        while (spawner.ActiveEnemies.Count == 0)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        spawner.SetSpawningEnabled(false);
        Check(director.Elapsed < 20d, $"Game time raced ahead of real time to {director.Elapsed:0.0} s.");
        var enemy = spawner.ActiveEnemies[0];
        Press(enemy, enemy.FirstKey == GameKey.Up ? GameKey.Down : GameKey.Up);
        Check(_sfx.CountPlaying(SfxId.KeyWrong) == 1, "Wrong key had no buzzer.");
        var glyphEvents = 0;
        var ticks = 0;
        enemy.Tag.GlyphCleared += _ => glyphEvents++;
        _sfx.Played += id => ticks += id == SfxId.KeyCorrect ? 1 : 0;
        foreach (Tap tap in enemy.Combo.ExpectedInputs()[0].Elements)
        {
            Press(enemy, tap.Key);
        }

        Check(run.Kills == 1, "Kill did not register.");
        // Counted as played: the 0.07 s tick can end before this check when the first kill's effects cause a hitch.
        Check(ticks >= 1,
            $"Correct key had no tick (combo {enemy.Combo.GlyphCount} glyphs, {glyphEvents} glyph events).");
        Check(_sfx.CountPlaying(SfxId.SlashLight) == 1 && _sfx.CountPlaying(SfxId.EnemyPop) == 1, "Kill had no slash and pop.");
        for (var i = 0; i < 6; i++)
        {
            _sfx.Play(SfxId.EnemyPop);
        }

        Check(_sfx.CountPlaying(SfxId.EnemyPop) == SoundRules.PopMaxVoices, "Pop polyphony is not capped at four voices.");
        // The opening sends two Gremlins; clear the rest so nothing reaches the hero during the music checks.
        foreach (var other in spawner.ActiveEnemies.ToArray())
        {
            foreach (Tap tap in other.Combo.ExpectedInputs()[0].Elements)
            {
                Press(other, tap.Key);
            }
        }

        Check(spawner.ActiveEnemies.Count == 0, "Opening enemies left on the street.");
        // Measured on the cleared street (spawning is off), so no enemy reaches the hero during the long window.
        var waveOne = await PhraseEnergy();
        Check(_music.LayerVolumeDb(false, 1) <= -59f, "The opening must still play the Base layer only.");

        await SkipStages(director, 2);
        await Wait(0.15);
        Check(_music.StingerPlayer.Playing && _music.StingerPlayer.Bus == "Stingers", "A new combo kind had no stinger.");
        Check(_music.DuckVolumeDb < -5f, "Stinger did not duck the music.");
        await Wait(0.85);
        Check(_music.LayerVolumeDb(false, 1) == 0f && _music.LayerVolumeDb(false, 2) <= -59f, "The 90 s stage must add the Drive layer only.");
        await Wait(2.2);
        Check(_music.DuckVolumeDb > -0.1f, "Music stayed ducked after the stinger.");
        var waveThree = await PhraseEnergy();
        GD.Print($"Music RMS: opening {waveOne:0.0000}, 90 s {waveThree:0.0000} ({waveThree / waveOne:0.00}x).");
        // Drive adds about 1.7 dB of power (an amplitude ratio near 1.22).
        Check(waveThree > waveOne * 1.1f, $"Drive layer did not intensify the music ({waveOne} -> {waveThree}).");

        await SkipStages(director, 2);
        await Wait(1.0);
        Check(_music.LayerVolumeDb(false, 2) == 0f, "The 220 s stage must add the Peak layer.");

        run.LoseLife();
        run.LoseLife();
        Check(_sfx.CountPlaying(SfxId.HitTaken) >= 1, "Life loss had no impact sound.");
        await Wait(1.0);
        Check(_music.LayerVolumeDb(false, 2) <= -59f, "Peak layer must drop at one life.");
        Check(_music.Heartbeat.Playing && _music.Heartbeat.VolumeDb > -1f, "Heartbeat did not fade in at one life.");
        Check(((AudioStreamWav)_music.Heartbeat.Stream).LoopMode == AudioStreamWav.LoopModeEnum.Forward, "Heartbeat does not loop.");

        var audio = game.GetNode<GameAudio>("GameAudio");
        audio.SetOverdrive(true);
        Check(_music.IsLowPassEnabled && Mathf.IsEqualApprox(_music.RunA.PitchScale, 0.95f), "Overdrive did not filter the music.");
        audio.SetOverdrive(false);
        Check(!_music.IsLowPassEnabled && _music.RunA.PitchScale == 1f, "Overdrive filter leaked.");

        await SkipStages(director, 2);
        await Wait(2.3);
        Check(_music.RunB.Playing && !_music.RunA.Playing, "The 420 s stage did not crossfade to the intense track.");

        run.LoseLife();
        await Wait(0.3);
        Check(_music.GameOverPlayer.Playing && !_music.RunB.Playing && !_music.Heartbeat.Playing, "Game over did not switch to the game-over loop.");
        Check(GetTree().Paused, "Game over should pause the tree.");
        await Wait(0.5);
        Check(await Energy(0.4) > 0.01f, "Game-over music is silent while the tree is paused.");
        GetTree().Paused = false;
        game.QueueFree();
    }

    // Run A is 140 BPM; a 4-bar phrase starting on a phrase boundary always covers equivalent music (the loop's two
    // 4-bar halves differ by under 1% in level, while single bars differ by up to 3 dB).
    private const double PhraseSeconds = 4 * 4 * 60d / 140d;

    private async Task<float> PhraseEnergy()
    {
        while (_music.RunA.GetPlaybackPosition() % PhraseSeconds > 0.1)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        return await Energy(PhraseSeconds);
    }

    /// <summary>RMS level of everything the Music bus outputs over the given real-time window.</summary>
    private async Task<float> Energy(double seconds)
    {
        _capture.ClearBuffer();
        var sum = 0d;
        long count = 0;
        var end = Time.GetTicksMsec() + (ulong)(seconds * 1000);
        while (Time.GetTicksMsec() < end)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            foreach (var frame in _capture.GetBuffer(_capture.GetFramesAvailable()))
            {
                sum += frame.X * frame.X + frame.Y * frame.Y;
                count += 2;
            }
        }

        return (float)Math.Sqrt(sum / Math.Max(count, 1));
    }

    /// <summary>F2 (debug builds) jumps the difficulty clock to the next stage.</summary>
    private async Task SkipStages(DifficultyDirector director, int count)
    {
        var target = director.CurrentStage + count;
        for (var i = 0; i < count; i++)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = false });
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        Check(director.CurrentStage == target, $"Expected stage {target}, got {director.CurrentStage}.");
    }

    private static void Press(EnemyController enemy, GameKey key) =>
        enemy.Feed(new InputFrame(new[] { key }, Array.Empty<GameKey>(), Time.GetTicksUsec() / 1_000_000d));

    private SignalAwaiter Wait(double seconds) =>
        ToSignal(GetTree().CreateTimer(seconds, processAlways: true), SceneTreeTimer.SignalName.Timeout);

    private static void Check(bool success, string reason)
    {
        if (!success)
        {
            throw new InvalidOperationException(reason);
        }
    }
}
