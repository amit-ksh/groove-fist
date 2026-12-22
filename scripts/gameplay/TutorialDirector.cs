using System.Threading.Tasks;
using Godot;
using RoninRumble.Combos;
using RoninRumble.Core;
using RoninRumble.Gameplay.Core;
using RoninRumble.Ui;

namespace RoninRumble.Gameplay;

/// <summary>
/// GDD 13.1 first-run tutorial: one slow Gremlin per lesson (J, then ← J, then [J+K]) with an explanation.
/// No lives are lost; a lesson that reaches the hero restarts. Finishing marks the tutorial done and starts Endless.
/// </summary>
public partial class TutorialDirector : Node
{
    private const float ApproachSeconds = 9f;
    private const double NextLessonDelay = 0.7;
    private const double FinishDelay = 2.2;

    private static readonly Vector3 North = new(0f, 0f, -1f);

    private EnemySpawner _spawner = null!;
    private HudController _hud = null!;
    private (Combo Combo, string Text)[] _lessons = null!;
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
        _hud = GetNode<HudController>("%Hud");
        GetNode<LivesManager>("%LivesManager").Enabled = false;
        _spawner.SetSpawningEnabled(false);
        _spawner.EnemyDefeated += OnDefeated;
        _spawner.EnemyContacted += OnContacted;
        var glyphs = GetNode<RoninRumble.Inputs.DeviceGlyphService>("/root/DeviceGlyphs");
        var a = glyphs.LabelFor("act_a");
        var b = glyphs.LabelFor("act_b");
        var left = glyphs.LabelFor("dir_left");
        _lessons = new[]
        {
            (Single(new Tap(GameKey.A)), $"TUTORIAL 1/3   Strike the Gremlin: press ○ ({a})"),
            (Single(new Tap(GameKey.Left), new Tap(GameKey.A)), $"TUTORIAL 2/3   Combos go in order: ← ({left}) then ○ ({a})"),
            (Single(new Chord(new[] { GameKey.A, GameKey.B })), $"TUTORIAL 3/3   Chords go together: ○ + △ ({a} + {b}) at once")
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
        _spawner.SpawnScripted(_lessons[_lesson].Combo, North, ApproachSeconds);
    }

    private async void OnDefeated(EnemyController enemy)
    {
        if (++_lesson < _lessons.Length)
        {
            await Delay(NextLessonDelay);
            if (IsInstanceValid(this) && IsInsideTree())
            {
                StartLesson();
            }

            return;
        }

        _hud.ShowHint("You're ready. Survive the swarm!");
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
        _hud.ShowHint("Too slow! Read the marks above it and try again.");
        await Delay(NextLessonDelay * 2);
        if (IsInstanceValid(this) && IsInsideTree())
        {
            StartLesson();
        }
    }

    private SignalAwaiter Delay(double seconds) =>
        ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static Combo Single(params ComboElement[] elements) =>
        new(new[] { new ComboPhase(elements) }, ComboModifier.None, false);
}
