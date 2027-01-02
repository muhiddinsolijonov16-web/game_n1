using System;

// Bitta levelning sozlamalari
public class LevelInfo
{
    public int Number;          // level raqami (1 dan cheksiz)
    public int BotCount;        // botlar soni (1-3)
    public int TerritoryCount;  // hududlar soni
    public int Seed;            // xarita raqami (bir xil seed = bir xil xarita)
    public float BotThinkSeconds;  // bot necha soniyada bir buyruq beradi (katta = oson)
    public int BotStartBonus;      // botning qo'shimcha boshlang'ich askari
    public int BotCapacityBonus;   // botning qo'shimcha qal'a sig'imi
    public float BotSpeed;         // bot askarlari tezligi ko'paytmasi
    public bool BotCoordinated;    // bir nechta qal'adan birga hujum qiladi
}

// Levellar cheksiz; qiyinlik MaxDifficultyLevel gacha o'sadi, keyin eng kuchli holatda qoladi
public static class LevelCatalog
{
    public const int MaxDifficultyLevel = 100;

    public static LevelInfo Get(int number)
    {
        if (number < 1) throw new ArgumentOutOfRangeException(nameof(number));

        var level = new LevelInfo { Number = number };

        if (number <= 3) { level.BotCount = 1; level.TerritoryCount = 8; }
        else if (number <= 9) { level.BotCount = 2; level.TerritoryCount = 10; }
        else { level.BotCount = 3; level.TerritoryCount = 12; }

        // 0 = 1-level, 1 = 100-level va undan keyin
        float t = (float)(Math.Min(number, MaxDifficultyLevel) - 1) / (MaxDifficultyLevel - 1);

        level.BotThinkSeconds = 4.5f - 3.5f * (float)Math.Sqrt(t); // 4.5 s dan 1 s gacha
        level.BotStartBonus = (int)Math.Round(40f * t);
        level.BotCapacityBonus = (int)Math.Round(40f * t);
        level.BotSpeed = 1f + 0.32f * t;
        level.BotCoordinated = number >= 30;

        // Xarita yoqmasa, shu sonni o'zgartirish mumkin
        level.Seed = 1000 + number * 37;

        return level;
    }
}
