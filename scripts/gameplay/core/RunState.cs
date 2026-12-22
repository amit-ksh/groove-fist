using System;

namespace RoninRumble.Gameplay.Core;

public sealed class RunState
{
    public const int StartingLives = 3;
    public const int MaximumLives = 5;
    public const long ExtraLifeScoreInterval = 50_000;
    public const int DecoyPassBonus = 250;

    private long _nextExtraLifeScore = ExtraLifeScoreInterval;
    private bool _lifeLostThisWave;

    public event Action? Changed;
    public event Action<int>? MilestoneReached;

    /// <summary>A strike landed (Overdrive charges on it).</summary>
    public event Action<Judgment>? HitRecorded;

    /// <summary>A miss or a struck decoy. Overdrive ends on either.</summary>
    public event Action? MistakeMade;

    /// <summary>Practice can start above wave 1; wave bonuses then count from the starting wave.</summary>
    public RunState(int startWave = 1)
    {
        if (startWave < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(startWave));
        }

        WaveReached = startWave;
    }

    public long Score { get; private set; }
    public int Lives { get; private set; } = StartingLives;
    /// <summary>Hits in a row; any miss, struck decoy or lost life resets it.</summary>
    public int Streak { get; private set; }
    public int BestStreak { get; private set; }
    public int Kills { get; private set; }
    public int WaveReached { get; private set; }
    public int InputAttempts { get; private set; }
    public int CorrectInputs { get; private set; }
    public int Perfects { get; private set; }
    public int Greats { get; private set; }
    public int Goods { get; private set; }
    public bool IsGameOver => Lives == 0;
    public double AccuracyPercent => InputAttempts == 0 ? 100d : CorrectInputs * 100d / InputAttempts;

    /// <summary>A strike that landed: scores, extends the streak and counts toward accuracy.</summary>
    public void RecordHit(Judgment judgment, long points)
    {
        if (judgment == Judgment.Miss)
        {
            throw new ArgumentOutOfRangeException(nameof(judgment), "A miss is not a hit; use RecordMiss.");
        }

        if (points < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(points));
        }

        if (IsGameOver)
        {
            return;
        }

        InputAttempts = checked(InputAttempts + 1);
        CorrectInputs = checked(CorrectInputs + 1);
        switch (judgment)
        {
            case Judgment.Perfect: Perfects++; break;
            case Judgment.Great: Greats++; break;
            default: Goods++; break;
        }

        AddPoints(points);
        Streak = checked(Streak + 1);
        BestStreak = Math.Max(BestStreak, Streak);
        HitRecorded?.Invoke(judgment);
        if (Streak is 10 or 25 or 50 or 100)
        {
            MilestoneReached?.Invoke(Streak);
        }

        Changed?.Invoke();
    }

    /// <summary>An enemy was defeated (its last hit landed).</summary>
    public void RecordKill()
    {
        if (IsGameOver)
        {
            return;
        }

        Kills = checked(Kills + 1);
        Changed?.Invoke();
    }

    /// <summary>A strike that found nothing in its window: the streak resets.</summary>
    public void RecordMiss()
    {
        if (IsGameOver)
        {
            return;
        }

        InputAttempts = checked(InputAttempts + 1);
        Streak = 0;
        MistakeMade?.Invoke();
        Changed?.Invoke();
    }
    public void LoseLife()
    {
        if (Lives == 0)
        {
            return;
        }

        Lives--;
        Streak = 0;
        _lifeLostThisWave = true;
        Changed?.Invoke();
    }

    public void AddPoints(long points)
    {
        if (points < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(points));
        }

        if (IsGameOver)
        {
            return;
        }

        Score = checked(Score + points);
        while (Score >= _nextExtraLifeScore)
        {
            _nextExtraLifeScore = checked(_nextExtraLifeScore + ExtraLifeScoreInterval);
            if (Lives < MaximumLives)
            {
                Lives++;
            }
        }

        Changed?.Invoke();
    }

    public void RecordDecoyPassed() => AddPoints(DecoyPassBonus);

    /// <summary>Striking a decoy is a miss: no points, and the streak resets.</summary>
    public void RecordDecoyStruck()
    {
        if (IsGameOver)
        {
            return;
        }

        InputAttempts = checked(InputAttempts + 1);
        Streak = 0;
        MistakeMade?.Invoke();
        Changed?.Invoke();
    }

    public void AdvanceWave()
    {
        if (IsGameOver)
        {
            return;
        }

        WaveReached = checked(WaveReached + 1);
        var clearBonus = checked((long)WaveReached * 1_000);
        AddPoints(_lifeLostThisWave ? clearBonus : clearBonus + clearBonus / 2);
        _lifeLostThisWave = false;
        Changed?.Invoke();
    }
}