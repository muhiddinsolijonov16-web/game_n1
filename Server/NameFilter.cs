/// <summary>Ismlardagi so'kinishlarni rad etadi. Ro'yxatni kerakcha to'ldiring.</summary>
public static class NameFilter
{
    // faqat boshqa so'z ichida deyarli uchramaydigan o'zaklar (oddiy ismlar bloklanmasin)
    private static readonly string[] Banned =
    [
        "jalab", "qotaq", "qotoq", "kotak", "dalbayob", "gandon", "haromi",
        "fuck", "shit", "bitch", "nigger",
        "блять", "сука", "хуй", "пизд", "ебал", "жалаб", "қотоқ", "далбаёб"
    ];

    // bo'sh joy va belgilar olib tashlanadi, raqam bilan yozilgan harflar tiklanadi
    public static bool IsAllowed(string name)
    {
        string plain = new(name.ToLowerInvariant()
            .Select(c => c switch { '0' => 'o', '1' => 'i', '3' => 'e', '4' => 'a', '5' => 's', _ => c })
            .Where(char.IsLetter).ToArray());
        return !Banned.Any(plain.Contains);
    }
}
