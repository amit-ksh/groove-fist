using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay.Core;
using RoninRumble.Ui;

namespace RoninRumble.Gameplay;

/// <summary>
/// GDD 13.1 first-run tutorial: one slow Punk per lesson, struck on the beat from the north, then the east, then the
/// north-east (two keys together). No lives are lost; a lesson that is missed or reaches the ring restarts.
/// Finishing marks the tutorial done and starts Endless.
/// </summary>
public partial class TutorialDirector : Node
{
    private const double ApproachBeats = 12d;
    private const double NextLessonDelay = 0.7;
    private const double FinishDelay = 2.2;

    private EnemySpawner _spawner = null!;
    private RhythmConductor _conductor = null!;
    private HudController _hud = null!;
    private (int Lane, string Text)[] _lessons = null!;
    private EnemyController? _current;
    private int _lesson;
    private bool _active;

    public int Lesson => _lesson;
    public bool IsActive => _active;

    public override void _Ready()
    {
        if (GetNode<GameState>("/root/GameState").Setup.Mode != GameMode.Tutorial)
        {
            return;
        }

        _active = true;
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
        _conductor = GetNode<RhythmConductor>("%Conductor");
        _hud = GetNode<HudController>("%Hud");
        GetNode<LivesManager>("%LivesManager").Enabled = false;
        _spawner.SetSpawningEnabled(false);
        _spawner.EnemyDefeated += OnDefeated;
        _spawner.EnemyContacted += OnContacted;
        var glyphs = GetNode<RoninRumble.Inputs.DeviceGlyphService>("/root/DeviceGlyphs");
        var up = glyphs.LabelFor("dir_up");
        var right = glyphs.LabelFor("dir_right");
        _lessons = new[]
        {
            (0, $"TUTORIAL 1/3   Strike as it touches the ring, on the beat: press ↑ ({up})"),
            (2, $"TUTORIAL 2/3   Press the direction it comes from: → ({right})"),
            (1, $"TUTORIAL 3/3   Diagonals take both keys together: ↑ + → ({up} + {right})")
        };
        StartLesson();
    }

    public override void _ExitTree()
    {
        if (_active)
        {
            _spawner.EnemyDefeated -= OnDefeated;
            _spawner.EnemyContacted -= OnContacted;
        }
    }

    private void StartLesson()
    {
        _hud.ShowHint(_lessons[_lesson].Text);
        var arrival = System.Math.Ceiling(_conductor.Beat) + ApproachBeats;
        _current = _spawner.SpawnScripted(_lessons[_lesson].Lane, arrival, ApproachBeats);
    }

    private async void OnDefeated(EnemyController enemy)
    {
        if (enemy != _current)
        {
            return;
        }

        if (++_lesson < _lessons.Length)
        {
            await Delay(NextLessonDelay);
            if (IsInstanceValid(this) && IsInsideTree())
            {
                StartLesson();
            }

            return;
        }

        _hud.ShowHint("You're ready. Hold the ring!");
        GetNode<SaveSystem>("/root/SaveSystem").MarkTutorialDone();
        GetNode<GameState>("/root/GameState").Setup = RunSetup.Endless();
        await Delay(FinishDelay);
        // The player may have quit to the menu meanwhile; only a live tutorial hands over to the run.
        if (IsInstanceValid(this) && IsInsideTree())
        {
            GetTree().ReloadCurrentScene();
        }
    }

    private async void OnContacted(EnemyController enemy)
    {
        _hud.ShowHint("Missed the beat! Watch the ring pulse and strike as it touches.");
        await Delay(NextLessonDelay * 2);
        if (IsInstanceValid(this) && IsInsideTree())
        {
            StartLesson();
        }
    }

    private SignalAwaiter Delay(double seconds) =>
        ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
