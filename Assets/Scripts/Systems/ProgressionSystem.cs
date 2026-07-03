using System;
using UnityEngine;

public class ProgressionSystem
{
    // XP needed to reach level (index = level, level 1 = 0 xp)
    static readonly int[] thresholds = { 0, 0, 50, 140, 280, 480, 730, 1030, 1380, 1780, 2230 };

    public int Level { get; private set; } = 1;
    public int Xp { get; private set; }

    public event Action<int> LevelUp;

    public int MaxLevel => thresholds.Length - 1;

    public void AddXp(int amount)
    {
        if (amount <= 0) return;
        Xp += amount;
        while (Level < MaxLevel && Xp >= thresholds[Level + 1])
        {
            Level++;
            LevelUp?.Invoke(Level);
        }
    }

    public int XpForNextLevel()
    {
        return Level >= MaxLevel ? 0 : thresholds[Level + 1];
    }

    public string ProgressLine()
    {
        if (Level >= MaxLevel) return $"Level {Level} (MAX)  XP {Xp}";
        return $"Level {Level}   XP {Xp}/{XpForNextLevel()}";
    }
}
