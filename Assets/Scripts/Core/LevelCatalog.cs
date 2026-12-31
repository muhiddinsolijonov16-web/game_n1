using System;

// Bitta levelning sozlamalari
public class LevelInfo
{
    public int Number;          // level raqami (1-20)
    public int BotCount;        // botlar soni (1-3)
    public int TerritoryCount;  // hududlar soni
    public int Seed;            // xarita raqami (bir xil seed = bir xil xarita)
    public float BotThinkSeconds;  // bot necha soniyada bir buyruq beradi (katta = oson)
}

// Barcha levellar ro'yxati (sof C#, Core papkasiga qo'yiladi)
public static class LevelCatalog
{
    public const int LevelCount = 20;

    // Level raqami bo'yicha sozlamani qaytaradi
    public static LevelInfo Get(int number)
    {
        if (number < 1 || number > LevelCount)
            throw new ArgumentOutOfRangeException(nameof(number));

        var level = new LevelInfo { Number = number };

        if (number <= 3)
        {
            level.BotCount = 1;
            level.TerritoryCount = 8;
        }
        else if (number <= 9)
        {
            level.BotCount = 2;
            level.TerritoryCount = 10;
        }
        else
        {
            level.BotCount = 3;
            level.TerritoryCount = 12;
        }

        // 1-levelda 4.5 s (oson), 20-levelda 1.8 s (qiyin)
        level.BotThinkSeconds = 4.5f - 2.7f * (number - 1) / (LevelCount - 1);

        // Xarita yoqmasa, shu sonni o'zgartirish mumkin
        level.Seed = 1000 + number * 37;

        return level;
    }
}