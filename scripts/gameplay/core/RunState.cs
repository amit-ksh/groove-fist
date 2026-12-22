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

    /// <summary>A wrong key or a struck decoy. Overdrive ends on either.</summary>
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
    public int CleanKills { get; private set; }
    public int BestStreak { get; private set; }
    public int Kills { get; private set; }
    public int WaveReached { get; private set; }
    public int InputAttempts { get; private set; }
    public int CorrectInputs { get; private set; }
    public bool IsGameOver => Lives == 0;
    public double AccuracyPercent => InputAttempts == 0 ? 100d : CorrectInputs * 100d / InputAttempts;

    public void RecordKill(long points)
    {
        if (points < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(points));
        }

        if (IsGameOver)
        {
            return;
        }

        AddPoints(points);
        CleanKills = checked(CleanKills + 1);
        BestStreak = Math.Max(BestStreak, CleanKills);
        Kills = checked(Kills + 1);

        if (CleanKills is 10 or 25 or 50 or 100)
        {
            MilestoneReached?.Invoke(CleanKills);
        }

        Changed?.Invoke();
    }

    public void RecordInput(bool correct)
    {
        if (IsGameOver)
        {
            return;
        }

        InputAttempts = checked(InputAttempts + 1);
        if (correct)
        {
            CorrectInputs = checked(CorrectInputs + 1);
        }
        else
        {
            CleanKills = 0;
            MistakeMade?.Invoke();
        }

        Changed?.Invoke();
    }

    public void LoseLife()
    {
        if (Lives == 0)
        {
            return;
        }

        Lives--;
        CleanKills = 0;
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

    /// <summary>Attacking a decoy is a mistake: no points, and the clean streak resets.</summary>
    public void RecordDecoyStruck()
    {
        if (IsGameOver)
        {
            return;
        }

        CleanKills = 0;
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