using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// 10 ta til. O'zbek, rus, ingliz shu yerda, qolganlari Resources/Lang faylida. Kalit - o'zbekcha matn.
    /// Yangi yozuv qo'shsangiz, jadvalga ham qo'shing (bo'lmasa o'zbekcha ko'rinadi).
    /// </summary>
    public static class L
    {
        private const string Key = "lang";
        private static int cached = -1;

        /// <summary>Tillar ro'yxati (o'z nomida). Tartibi o'zgarmasin: tanlov raqam bilan saqlanadi.</summary>
        public static readonly string[] Names =
        {
            "O'zbekcha", "Русский", "English", "Türkçe", "Español",
            "Português", "Français", "Deutsch", "Indonesia", "Italiano"
        };

        /// <summary>Bayroq rasmlari (Resources/UI2), Names bilan bir xil tartibda.</summary>
        public static readonly string[] Flags =
        {
            "flag_uz", "flag_ru", "flag_en", "flag_tr", "flag_es",
            "flag_pt", "flag_fr", "flag_de", "flag_id", "flag_it"
        };

        private const int FirstFileLanguage = 3; // shundan boshlab tarjimalar fayldan olinadi
        private const int DefaultLanguage = 2; // inglizcha: o'yinchi til tanlamagan bo'lsa
        private static Dictionary<string, string[]> more;

        /// <summary>Tanlangan til raqami (Names bo'yicha).</summary>
        public static int Language
        {
            get
            {
                if (cached < 0) cached = Mathf.Clamp(PlayerPrefs.GetInt(Key, DefaultLanguage), 0, Names.Length - 1);
                return cached;
            }
            set
            {
                cached = Mathf.Clamp(value, 0, Names.Length - 1);
                PlayerPrefs.SetInt(Key, cached);
                PlayerPrefs.Save();
            }
        }

        public static string T(string uz)
        {
            if (string.IsNullOrEmpty(uz) || Language == 0) return uz;

            if (Language >= FirstFileLanguage)
            {
                int column = Language - FirstFileLanguage;
                if (More.TryGetValue(uz, out string[] row) && column < row.Length) return row[column];
            }

            // faylda topilmasa, chet tillarida inglizcha ko'rinadi
            int index = Language == 1 ? 0 : 1;
            return Table.TryGetValue(uz, out string[] other) ? other[index] : uz;
        }

        public static string F(string uz, params object[] args) => string.Format(T(uz), args);

        // Resources/Lang/translations.txt: o'zbekcha kalit va 7 ta til, TAB bilan ajratilgan
        private static Dictionary<string, string[]> More
        {
            get
            {
                if (more != null) return more;

                more = new Dictionary<string, string[]>();
                TextAsset file = Resources.Load<TextAsset>("Lang/translations");
                if (file == null)
                {
                    Debug.LogWarning("[L] Tarjima fayli topilmadi: Lang/translations");
                    return more;
                }

                foreach (string line in file.text.Split('\n'))
                {
                    string[] parts = line.TrimEnd('\r').Split('\t');
                    if (parts.Length < 2) continue;

                    var values = new string[parts.Length - 1];
                    System.Array.Copy(parts, 1, values, 0, values.Length);
                    more[parts[0]] = values;
                }

                return more;
            }
        }

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "O'YNASH", new[] { "ИГРАТЬ", "PLAY" } },
            { "DAVOM ETISH", new[] { "ПРОДОЛЖИТЬ", "CONTINUE" } },
            { "Boshqa o'yin", new[] { "Другая игра", "Other game" } },
            { "KUNLIK VAZIFA", new[] { "ЕЖЕДНЕВНОЕ ЗАДАНИЕ", "DAILY QUEST" } },
            { "KUNLIK VAZIFALAR", new[] { "ЗАДАНИЯ ДНЯ", "DAILY QUESTS" } },
            { "LABORATORIYA", new[] { "ЛАБОРАТОРИЯ", "LABORATORY" } },
            { "DO'KON", new[] { "МАГАЗИН", "SHOP" } },
            { "Orqaga", new[] { "Назад", "Back" } },
            { "O'YIN REJIMINI TANLANG", new[] { "ВЫБЕРИТЕ РЕЖИМ", "CHOOSE GAME MODE" } },
            { "1 vs 1", new[] { "1 на 1", "1 vs 1" } },
            { "1 vs 3", new[] { "1 против 3", "1 vs 3" } },
            { "BOTGA QARSHI", new[] { "ПРОТИВ БОТОВ", "VS BOTS" } },
            { "Online duel: siz va bitta raqib", new[] { "Онлайн дуэль: вы и один соперник", "Online duel: you and one rival" } },
            { "Online: hamma o'zi uchun, 4 o'yinchi", new[] { "Онлайн: каждый за себя, 4 игрока", "Online: free for all, 4 players" } },
            { "Offline: cheksiz level", new[] { "Офлайн: ∞ уровней", "Offline: ∞ levels" } },
            { "LEVEL TANLASH", new[] { "ВЫБОР УРОВНЯ", "SELECT LEVEL" } },
            { "Jami yulduzlar", new[] { "Всего звёзд", "Total stars" } },
            { "PROFIL", new[] { "ПРОФИЛЬ", "PROFILE" } },
            { "Ism", new[] { "Имя", "Name" } },
            { "Daraja", new[] { "Уровень", "Rank" } },
            { "Yangi boshlovchi", new[] { "Новичок", "Rookie" } },
            { "Askar", new[] { "Солдат", "Soldier" } },
            { "Serjant", new[] { "Сержант", "Sergeant" } },
            { "Leytenant", new[] { "Лейтенант", "Lieutenant" } },
            { "Kapitan", new[] { "Капитан", "Captain" } },
            { "Mayor", new[] { "Майор", "Major" } },
            { "Polkovnik", new[] { "Полковник", "Colonel" } },
            { "General", new[] { "Генерал", "General" } },
            { "O'yinlar", new[] { "Игры", "Games" } },
            { "G'alabalar", new[] { "Победы", "Wins" } },
            { "Yulduzlar", new[] { "Звёзды", "Stars" } },
            { "Reyting", new[] { "Рейтинг", "Rating" } },
            { "Statistika", new[] { "Статистика", "Statistics" } },
            { "Eng yuqori level:", new[] { "Лучший уровень:", "Best level:" } },
            { "Umumiy o'yin vaqti:", new[] { "Время в игре:", "Play time:" } },
            { "Yuborilgan askarlar:", new[] { "Отправлено солдат:", "Soldiers sent:" } },
            { "Ulashish", new[] { "Поделиться", "Share" } },
            { "Statistikani tozalash", new[] { "Сбросить статистику", "Reset statistics" } },
            { "Do'stlar", new[] { "Друзья", "Friends" } },
            { "Liderlar", new[] { "Лидеры", "Leaders" } },
            { "Nusxalandi", new[] { "Скопировано", "Copied" } },
            { "ID nusxalash", new[] { "Копировать ID", "Copy ID" } },
            { "Tasdiqlash uchun yana bosing", new[] { "Нажмите ещё раз", "Tap again to confirm" } },
            { "Statistika tozalandi", new[] { "Статистика сброшена", "Statistics cleared" } },
            { "Men Ordenix o'ynayapman! Ismim: {0}, yulduzlar: {1}/60. Meni do'st qilib qo'shing, ID: {2}", new[] { "Я играю в Ordenix! Имя: {0}, звёзды: {1}/60. Добавь меня в друзья, ID: {2}", "I'm playing Ordenix! Name: {0}, stars: {1}/60. Add me as a friend, ID: {2}" } },
            { "Ism 3-16 ta belgi bo'lsin", new[] { "Имя: от 3 до 16 знаков", "Name must be 3-16 characters" } },
            { "Bu ism mumkin emas", new[] { "Это имя недопустимо", "This name is not allowed" } },
            { "Ism saqlandi, internet bo'lganda yuboriladi", new[] { "Имя сохранено, отправим при подключении", "Name saved, will be sent when online" } },
            { "Saqlandi", new[] { "Сохранено", "Saved" } },
            { "Kutilmoqda...", new[] { "Подождите...", "Please wait..." } },
            { "Yuklanmoqda...", new[] { "Загрузка...", "Loading..." } },
            { "SOZLAMALAR", new[] { "НАСТРОЙКИ", "SETTINGS" } },
            { "Til / Language", new[] { "Язык / Language", "Language" } },
            { "O'zbekcha", new[] { "Русский", "English" } },
            { "Musiqa", new[] { "Музыка", "Music" } },
            { "Effektlar", new[] { "Эффекты", "Effects" } },
            { "Titrash", new[] { "Вибрация", "Vibration" } },
            { "Google bilan ulash", new[] { "Подключить Google", "Connect Google" } },
            { "Ulash", new[] { "Подключить", "Connect" } },
            { "Saqlash", new[] { "Сохранить", "Save" } },
            { "Kodni nusxalash", new[] { "Копировать код", "Copy code" } },
            { "Koddan tiklash", new[] { "Восстановить", "Restore" } },
            { "Hisobni o'chirish", new[] { "Удалить аккаунт", "Delete account" } },
            { "Maxfiylik siyosati", new[] { "Конфиденциальность", "Privacy policy" } },
            { "Nusxalandi. Kodni hech kimga bermang!", new[] { "Скопировано. Никому не давайте код!", "Copied. Never share this code!" } },
            { "Kodni nusxalab, yana bir marta bosing", new[] { "Скопируйте код и нажмите ещё раз", "Copy the code, then tap again" } },
            { "Tekshirilmoqda...", new[] { "Проверка...", "Checking..." } },
            { "Tiklandi. O'yinni qayta oching", new[] { "Восстановлено. Перезапустите игру", "Restored. Restart the game" } },
            { "Google'da boshqa hisob bor. O'tish uchun yana bosing", new[] { "В Google другой аккаунт. Нажмите ещё раз", "Google has another account. Tap again to switch" } },
            { "Google ulandi. O'yinni qayta oching", new[] { "Google подключён. Перезапустите игру", "Google connected. Restart the game" } },
            { "Hammasi o'chadi! Tasdiqlash uchun yana bosing", new[] { "Всё будет удалено! Нажмите ещё раз", "Everything will be deleted! Tap again" } },
            { "O'chirilmoqda...", new[] { "Удаление...", "Deleting..." } },
            { "Hisob o'chirildi. O'yinni qayta oching", new[] { "Аккаунт удалён. Перезапустите игру", "Account deleted. Restart the game" } },
            { "Kod noto'g'ri", new[] { "Неверный код", "Wrong code" } },
            { "Bu hozirgi hisobingiz", new[] { "Это ваш текущий аккаунт", "This is your current account" } },
            { "Bunday hisob topilmadi", new[] { "Аккаунт не найден", "Account not found" } },
            { "Serverga ulanib bo'lmadi", new[] { "Нет связи с сервером", "Cannot reach the server" } },
            { "Qaytadan kiring", new[] { "Войдите снова", "Sign in again" } },
            { "Bu hisobga boshqa Google ulangan", new[] { "К аккаунту привязан другой Google", "Another Google is linked" } },
            { "Google tasdiqlanmadi", new[] { "Google не подтверждён", "Google not verified" } },
            { "O'chirib bo'lmadi, keyinroq urinib ko'ring", new[] { "Не удалось удалить, попробуйте позже", "Could not delete, try later" } },
            { "Bekor qilindi", new[] { "Отменено", "Cancelled" } },
            { "Google javob bermadi", new[] { "Google не отвечает", "Google did not respond" } },
            { "Google bilan kirib bo'lmadi", new[] { "Не удалось войти через Google", "Google sign-in failed" } },
            { "Google faqat telefonda ishlaydi", new[] { "Google работает только на телефоне", "Google works on phone only" } },
            { "Yangilanish vaqti", new[] { "До обновления", "Resets in" } },
            { "{0} ta jangda qatnashing", new[] { "Сыграйте {0} боя", "Play {0} battles" } },
            { "{0} daqiqa o'yinda bo'ling", new[] { "Проведите в игре {0} минут", "Play for {0} minutes" } },
            { "{0} ta jangda g'alaba qozoning", new[] { "Победите в {0} боях", "Win {0} battles" } },
            { "{0} ta online jang o'ynang", new[] { "Сыграйте {0} онлайн-бой", "Play {0} online battle" } },
            { "Olish", new[] { "Забрать", "Claim" } },
            { "Olindi", new[] { "Получено", "Claimed" } },
            { "Barcha vazifalarni bajaring va sandiqni oling!", new[] { "Выполните все задания и откройте сундук!", "Complete all quests to open the chest!" } },
            { "Internet yo'q yoki server o'chiq", new[] { "Нет интернета или сервер выключен", "No internet or server is off" } },
            { "Mukofotni hozir olib bo'lmaydi", new[] { "Сейчас награду получить нельзя", "Reward not available right now" } },
            { "Olmos", new[] { "Алмазы", "Gems" } },
            { "Tanga", new[] { "Монеты", "Coins" } },
            { "Ko'rinish", new[] { "Облики", "Skins" } },
            { "Olmos qo'shildi!", new[] { "Алмазы начислены!", "Gems added!" } },
            { "Do'kon hozir mavjud emas", new[] { "Магазин сейчас недоступен", "Store is unavailable" } },
            { "Xarid bekor qilindi", new[] { "Покупка отменена", "Purchase cancelled" } },
            { "To'lov kutilmoqda. Olmos keyinroq qo'shiladi", new[] { "Ожидаем оплату. Алмазы придут позже", "Payment pending. Gems will arrive later" } },
            { "Xaridni tekshirib bo'lmadi, keyinroq qo'shiladi", new[] { "Не удалось проверить покупку, начислим позже", "Could not verify yet, gems will be added later" } },
            { "Xarid tasdiqlanmadi", new[] { "Покупка не подтверждена", "Purchase was not verified" } },
            { "Tez orada", new[] { "Скоро", "Soon" } },
            { "{0} Tanga", new[] { "{0} монет", "{0} coins" } },
            { "{0} Olmos", new[] { "{0} алмазов", "{0} gems" } },
            { "Almashtirish", new[] { "Обменять", "Exchange" } },
            { "Tangani olmosga almashtiring", new[] { "Обменяйте монеты на алмазы", "Trade coins for gems" } },
            { "Olmosni tangaga almashtiring", new[] { "Обменяйте алмазы на монеты", "Trade gems for coins" } },
            { "Tanlangan", new[] { "Выбран", "Selected" } },
            { "Tanlash", new[] { "Выбрать", "Select" } },
            { "Tanga yetarli emas", new[] { "Не хватает монет", "Not enough coins" } },
            { "Olmos yetarli emas", new[] { "Не хватает алмазов", "Not enough gems" } },
            { "Xarid amalga oshmadi", new[] { "Покупка не удалась", "Purchase failed" } },
            { "Internet yo'q: mukofot olib bo'lmaydi", new[] { "Нет интернета: награды недоступны", "Offline: rewards unavailable" } },
            { "Internet yo'q: xarid qilib bo'lmaydi", new[] { "Нет интернета: покупки недоступны", "Offline: purchases unavailable" } },
            { "Qizil", new[] { "Красный", "Red" } },
            { "Ko'k", new[] { "Синий", "Blue" } },
            { "Yashil", new[] { "Зелёный", "Green" } },
            { "Sariq", new[] { "Жёлтый", "Yellow" } },
            { "Binafsha", new[] { "Фиолетовый", "Purple" } },
            { "To'q sariq", new[] { "Оранжевый", "Orange" } },
            { "Qora", new[] { "Чёрный", "Black" } },
            { "Oltin", new[] { "Золотой", "Gold" } },
            { "Harbiy", new[] { "Военный", "Military" } },
            { "Askar tezligi", new[] { "Скорость солдат", "Soldier speed" } },
            { "Boshlang'ich askarlar", new[] { "Стартовые солдаты", "Starting soldiers" } },
            { "Tank kuchi", new[] { "Сила танка", "Tank power" } },
            { "Qal'a sig'imi", new[] { "Вместимость крепости", "Castle capacity" } },
            { "Raketa kuchi", new[] { "Сила ракеты", "Rocket power" } },
            { "Yopiq", new[] { "Закрыто", "Locked" } },
            { "To'liq", new[] { "Максимум", "Max" } },
            { "Avval askar kuchaytirishlarini to'ldiring", new[] { "Сначала прокачайте солдат", "Max out soldier upgrades first" } },
            { "Avval tankni to'liq kuchaytiring", new[] { "Сначала прокачайте танк", "Max out the tank first" } },
            { "Avval qal'a sig'imini oshiring", new[] { "Сначала увеличьте вместимость крепости", "Upgrade castle capacity first" } },
            { "Level {0}", new[] { "Уровень {0}", "Level {0}" } },
            { "Askar: {0}", new[] { "Солдат: {0}", "Soldiers: {0}" } },
            { "Menyu", new[] { "Меню", "Menu" } },
            { "Siz", new[] { "Вы", "You" } },
            { "Bot", new[] { "Бот", "Bot" } },
            { "Raqib", new[] { "Соперник", "Rival" } },
            { "G'ALABA!", new[] { "ПОБЕДА!", "VICTORY!" } },
            { "MAG'LUBIYAT", new[] { "ПОРАЖЕНИЕ", "DEFEAT" } },
            { "DURANG", new[] { "НИЧЬЯ", "DRAW" } },
            { "Sizning hududingiz: {0}%", new[] { "Ваша территория: {0}%", "Your territory: {0}%" } },
            { "Reyting: {0}", new[] { "Рейтинг: {0}", "Rating: {0}" } },
            { "Keyingi level", new[] { "Следующий уровень", "Next level" } },
            { "Qayta o'ynash", new[] { "Играть снова", "Play again" } },
            { "Levellar", new[] { "Уровни", "Levels" } },
            { "Bekor qilish", new[] { "Отмена", "Cancel" } },
            { "Raqib qidirilmoqda", new[] { "Ищем соперника", "Searching for a rival" } },
            { "3 ta raqib kutilmoqda", new[] { "Ждём 3 соперников", "Waiting for 3 rivals" } },
            { "Do'stingiz kutilmoqda", new[] { "Ждём друга", "Waiting for your friend" } },
            { "{0} soniya", new[] { "{0} сек", "{0} s" } },
            { "Raqib topilmadi", new[] { "Соперник не найден", "No rival found" } },
            { "Do'stingiz javob bermadi", new[] { "Друг не ответил", "Friend did not answer" } },
            { "Aloqa uzildi", new[] { "Связь потеряна", "Connection lost" } },
            { "Aloqa uzildi, qayta ulanmoqda...", new[] { "Связь потеряна, переподключаемся...", "Reconnecting..." } },
            { "Server javobi noto'g'ri. O'yinni yangilang", new[] { "Ошибка сервера. Обновите игру", "Bad server reply. Update the game" } },
            { "Xaritani ochib bo'lmadi", new[] { "Не удалось открыть карту", "Could not open the map" } },
            { "O'yin allaqachon tugagan", new[] { "Игра уже закончена", "The game has already ended" } },
            { "Raqib uzildi, kutilmoqda...", new[] { "Соперник отключился, ждём...", "Rival disconnected, waiting..." } },
            { "Raqib qaytdi", new[] { "Соперник вернулся", "Rival is back" } },
            { "Siz o'yindan chiqdingiz. Kuzating yoki Menyu'ni bosing", new[] { "Вы выбыли. Смотрите или нажмите Меню", "You are out. Watch or tap Menu" } },
            { "{0} dan ko'p askari bor qal'adan nishonga torting", new[] { "Тяните к цели из крепости, где больше {0} солдат", "Drag to a target from a castle with more than {0} soldiers" } },
            { "Raqib yoki neytral hududga tashlang", new[] { "Отпустите на вражеской или нейтральной земле", "Drop on an enemy or neutral region" } },
            { "Qo'shni qal'ada kamida {0} askar kerak", new[] { "В соседней крепости нужно минимум {0} солдат", "Neighbor castle needs {0}+ soldiers" } },
            { "Bitta qal'ada kamida {0} askar kerak", new[] { "В крепости нужно минимум {0} солдат", "A castle needs {0}+ soldiers" } },
            { "Bu qal'ada askar yetarli emas", new[] { "В этой крепости мало солдат", "Not enough soldiers here" } },
            { "Bu nishonga otib bo'lmaydi", new[] { "По этой цели стрелять нельзя", "Cannot fire at this target" } },
            { "Qal'ada askar yetarli emas", new[] { "В крепости мало солдат", "Not enough soldiers" } },
            { "Bu yo'nalishga yuborib bo'lmaydi", new[] { "Туда отправить нельзя", "Cannot send there" } },
            { "LIDERLAR", new[] { "ЛИДЕРЫ", "LEADERS" } },
            { "DO'STLAR", new[] { "ДРУЗЬЯ", "FRIENDS" } },
            { "Hali online o'yin o'ynalmagan", new[] { "Онлайн-игр ещё не было", "No online games yet" } },
            { "Jadvalga kirish uchun online o'ynang", new[] { "Играйте онлайн, чтобы попасть в таблицу", "Play online to enter the table" } },
            { "Do'stingiz ID si", new[] { "ID друга", "Friend's ID" } },
            { "Qo'shish", new[] { "Добавить", "Add" } },
            { "Keyingi sahifa", new[] { "Следующая", "Next page" } },
            { "Chaqirish", new[] { "Позвать", "Invite" } },
            { "Qabul qilish", new[] { "Принять", "Accept" } },
            { "{0} chaqiryapti: o'ynash", new[] { "{0} зовёт: играть", "{0} invites you: play" } },
            { "Hali do'stingiz yo'q", new[] { "Пока нет друзей", "No friends yet" } },
            { "ID raqamini yozing", new[] { "Введите ID", "Enter an ID" } },
            { "Do'st qo'shildi", new[] { "Друг добавлен", "Friend added" } },
            { "So'rov yuborildi", new[] { "Запрос отправлен", "Request sent" } },
            { "O'chirildi", new[] { "Удалено", "Removed" } },
            { "Bunday ID topilmadi", new[] { "ID не найден", "ID not found" } },
            { "O'zingizni qo'sha olmaysiz", new[] { "Нельзя добавить себя", "You cannot add yourself" } },
            { "Sizning ID: {0}", new[] { "Ваш ID: {0}", "Your ID: {0}" } },
            { "{0} soat {1} daq", new[] { "{0}ч {1}м", "{0}h {1}m" } },
            { "QAL'ALAR", new[] { "КРЕПОСТИ", "CASTLES" } },
            { "Sotib olish", new[] { "Купить", "Buy" } },
            { "Do'konga o'tish", new[] { "В магазин", "Go to shop" } },
        };
    }
}
