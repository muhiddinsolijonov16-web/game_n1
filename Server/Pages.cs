using System.Net;

/// <summary>Play Store talab qiladigan veb-sahifalar: maxfiylik siyosati va hisobni o'chirish.</summary>
public static class Pages
{
    private const string Updated = "2027-01-01";

    public static IResult Privacy() => Page("Ordenix: maxfiylik siyosati / Privacy Policy", $"""
        <h1>Ordenix: maxfiylik siyosati</h1>
        <p>Ishlab chiquvchi: Uznovagames. Yangilangan sana: {Updated}.</p>
        <h2>Qanday ma'lumot saqlanadi</h2>
        <ul>
          <li>Tasodifiy yaratilgan hisob kalitining izi (xesh).</li>
          <li>O'yindagi ism, o'yin va g'alabalar soni, reyting, tanga, olmos, kuchaytirishlar, skinlar, kunlik vazifalar.</li>
          <li>Online o'yinlar tarixi va do'stlar ro'yxati.</li>
          <li>Xarid qilsangiz: xarid raqami, mahsulot va sana. To'lovni Google Play bajaradi, karta ma'lumotlari bizga kelmaydi.</li>
          <li>Google bilan ulansangiz: faqat Google hisobingizning identifikatori. Email, ism va rasmingiz saqlanmaydi.</li>
          <li>IP manzil: serverni suiiste'moldan himoya qilish uchun vaqtincha ishlatiladi.</li>
        </ul>
        <h2>Nima uchun</h2>
        <p>Profilni saqlash, online o'yin, reyting va do'stlar ishlashi hamda firibgarlikdan himoya uchun.</p>
        <h2>Kimga ko'rinadi</h2>
        <p>O'yindagi ismingiz, ID va reytingingizni boshqa o'yinchilar ko'rishi mumkin. Ma'lumotlaringiz sotilmaydi. O'yinda reklama va analitika kutubxonalari yo'q. Google orqali kirishda va xaridda Google hamda Unity In-App Purchasing xizmatlaridan foydalaniladi.</p>
        <h2>Saqlash va o'chirish</h2>
        <p>Ma'lumotlar internetda shifrlangan aloqa (HTTPS) orqali uzatiladi va hisobni o'chirguningizcha saqlanadi. <a href="/delete-account">Hisobni o'chirish</a>.</p>
        <p>Aloqa: {Email()}</p>

        <hr>
        <h1>Ordenix: Privacy Policy</h1>
        <p>Developer: Uznovagames. Last updated: {Updated}.</p>
        <h2>Data we store</h2>
        <ul>
          <li>A hash of a randomly generated account key.</li>
          <li>In-game name, games and wins, rating, coins, gems, upgrades, skins and daily quests.</li>
          <li>Online match history and friend list.</li>
          <li>If you buy gems: order number, product and date. Google Play processes the payment; we never receive your card details.</li>
          <li>If you connect Google: only your Google account identifier. We do not store your email, name or picture.</li>
          <li>IP address: used temporarily to protect the server from abuse.</li>
        </ul>
        <h2>Why</h2>
        <p>To keep your profile and to run online matches, the leaderboard, friends and cheat protection.</p>
        <h2>Who can see it</h2>
        <p>Other players can see your in-game name, ID and rating. We do not sell your data. The game has no advertising or analytics libraries. Sign-in and purchases use Google services and Unity In-App Purchasing.</p>
        <h2>Retention and deletion</h2>
        <p>Data is sent over an encrypted connection (HTTPS) and kept until you delete your account. <a href="/delete-account">Delete account</a>.</p>
        <p>Contact: {Email()}</p>
        """);

    public static IResult DeleteAccount() => Page("Ordenix: hisobni o'chirish / Delete account", $"""
        <h1>Ordenix (Uznovagames): hisobni o'chirish</h1>
        <p>O'yin ichida: Sozlamalar &gt; Hisobni o'chirish (ikki marta bosiladi).</p>
        <p>O'yin o'rnatilmagan bo'lsa, {Email()} manziliga o'yindagi ismingiz va ID raqamingizni yuboring.</p>
        <p>Profil, tanga, olmos, reyting, do'stlar va o'yinlar tarixi butunlay o'chiriladi. Xarid yozuvlari hisobdan uzilgan holda saqlanadi.</p>
        <hr>
        <h1>Ordenix (Uznovagames): delete your account</h1>
        <p>In the game: Settings &gt; Delete account (tap twice).</p>
        <p>If the game is not installed, send your in-game name and ID to {Email()}.</p>
        <p>Your profile, coins, gems, rating, friends and match history are permanently deleted. Purchase records are kept, unlinked from your account.</p>
        """);

    private static string Email() =>
        WebUtility.HtmlEncode(Environment.GetEnvironmentVariable("CONTACT_EMAIL") ?? "(email sozlanmagan)");

    private static IResult Page(string title, string body) => Results.Content($$"""
        <!doctype html>
        <html lang="uz">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>{{title}}</title>
        <style>body{font-family:sans-serif;line-height:1.6;max-width:720px;margin:auto;padding:16px}</style>
        </head>
        <body>
        {{body}}
        </body>
        </html>
        """, "text/html; charset=utf-8");
}
