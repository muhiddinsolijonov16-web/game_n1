#nullable enable
using System.Security.Cryptography;
using System.Text;
using Game.Core;
using Npgsql;

/// <summary>O'yinchilar bazasi. Token ochiq saqlanmaydi, faqat SHA-256 izi.</summary>
public sealed class Db(string connectionString)
{
    private readonly NpgsqlDataSource _source = NpgsqlDataSource.Create(connectionString);

    public async Task Init()
    {
        await using var command = _source.CreateCommand("""
            create table if not exists players (
                id         bigint generated always as identity primary key,
                token_hash bytea not null unique,
                name       text not null,
                games      integer not null default 0,
                wins       integer not null default 0,
                created_at timestamptz not null default now()
            );
            alter table players add column if not exists coins integer not null default 0;
            alter table players add column if not exists gems integer not null default 0;
            alter table players add column if not exists speed integer not null default 0;
            alter table players add column if not exists start_hp integer not null default 0;
            alter table players add column if not exists tank integer not null default 0;
            alter table players add column if not exists rocket integer not null default 0;
            alter table players add column if not exists capacity integer not null default 0;
            alter table players add column if not exists skins integer not null default 15;
            alter table players add column if not exists last_claim bigint not null default 0;
            alter table players add column if not exists reward_clock timestamptz not null default 'epoch';
            alter table players add column if not exists rating integer not null default 1000;
            alter table players add column if not exists reward_day date not null default 'epoch';
            alter table players add column if not exists day_coins integer not null default 0;
            alter table players add column if not exists claimed_levels integer not null default 0;
            alter table players add column if not exists reward_level integer not null default 0;
            update players set reward_level = length(ltrim((claimed_levels::bit(32))::text, '0'))
                where reward_level = 0 and claimed_levels > 0;
            create table if not exists matches (
                first_id  bigint not null,
                second_id bigint not null,
                winner_id bigint not null,
                played_at timestamptz not null default now()
            );
            create index if not exists matches_pair on matches (least(first_id, second_id), greatest(first_id, second_id), played_at);
            create table if not exists friends (
                from_id  bigint not null,
                to_id    bigint not null,
                accepted boolean not null default false,
                primary key (from_id, to_id)
            );
            alter table players add column if not exists google_sub text;
            alter table players add column if not exists quest_day integer not null default 0;
            alter table players add column if not exists quest_mask integer not null default 0;
            create unique index if not exists players_google on players (google_sub);
            create table if not exists purchases (
                token_hash bytea primary key,
                player_id  bigint not null,
                product    text not null,
                gems       integer not null,
                order_id   text not null,
                created_at timestamptz not null default now()
            )
            """);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Bu token bilan hisob bormi.</summary>
    public async Task<bool> Exists(string token)
    {
        await using var command = _source.CreateCommand("select 1 from players where token_hash = $1");
        command.Parameters.AddWithValue(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync();
    }

    /// <summary>Mehmon hisobi: token birinchi marta kelsa, yangi o'yinchi yaratiladi.</summary>
    public async Task<ProfileState> GetOrCreate(string token)
    {
        await using var command = _source.CreateCommand("""
            insert into players (token_hash, name) values ($1, $2)
            on conflict (token_hash) do update set token_hash = excluded.token_hash
            returning id, name, games, wins, coins, gems, speed, start_hp, tank, rocket, skins, last_claim, rating, quest_day, quest_mask, capacity, reward_level
            """);
        command.Parameters.AddWithValue(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        command.Parameters.AddWithValue("Askar" + Random.Shared.Next(1000, 10000));
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return new ProfileState
        {
            Id = reader.GetInt64(0),
            Name = reader.GetString(1),
            Games = reader.GetInt32(2),
            Wins = reader.GetInt32(3),
            Coins = reader.GetInt32(4),
            Gems = reader.GetInt32(5),
            Levels = [reader.GetInt32(6), reader.GetInt32(7), reader.GetInt32(8), reader.GetInt32(9), reader.GetInt32(15)],
            Skins = reader.GetInt32(10),
            LastClaim = reader.GetInt64(11),
            Rating = reader.GetInt32(12),
            QuestDay = reader.GetInt32(13),
            QuestMask = reader.GetInt32(14),
            RewardLevel = reader.GetInt32(16)
        };
    }

    public enum LinkResult { Ok, OtherAccount, AnotherGoogle }

    /// <summary>
    /// Qurilmadagi hisobga Google'ni ulaydi. Google boshqa hisobda bo'lsa, switchAccount = true
    /// bo'lgandagina qurilma o'sha hisobga o'tkaziladi.
    /// </summary>
    public async Task<LinkResult> LinkGoogle(string token, string sub, bool switchAccount)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        await using var connection = await _source.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        long me = 0, owner = 0;
        string? mine = null;
        await using (var select = new NpgsqlCommand(
            "select id, google_sub, token_hash = $1 from players where token_hash = $1 or google_sub = $2 order by id for update",
            connection, transaction))
        {
            select.Parameters.AddWithValue(hash);
            select.Parameters.AddWithValue(sub);
            await using var reader = await select.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                long id = reader.GetInt64(0);
                string? linked = reader.IsDBNull(1) ? null : reader.GetString(1);
                if (reader.GetBoolean(2)) { me = id; mine = linked; }
                if (linked == sub) owner = id;
            }
        }

        if (owner == 0)
        {
            if (mine is not null) return LinkResult.AnotherGoogle;
            await using var link = new NpgsqlCommand(
                "update players set google_sub = $2 where id = $1", connection, transaction);
            link.Parameters.AddWithValue(me);
            link.Parameters.AddWithValue(sub);
            await link.ExecuteNonQueryAsync();
        }
        else if (owner != me)
        {
            if (!switchAccount) return LinkResult.OtherAccount;
            // token bitta: mehmon hisobidan olinib, Google hisobiga beriladi
            await using var free = new NpgsqlCommand(
                "update players set token_hash = $2 where id = $1", connection, transaction);
            free.Parameters.AddWithValue(me);
            free.Parameters.AddWithValue(RandomNumberGenerator.GetBytes(32));
            await free.ExecuteNonQueryAsync();

            await using var take = new NpgsqlCommand(
                "update players set token_hash = $2 where id = $1", connection, transaction);
            take.Parameters.AddWithValue(owner);
            take.Parameters.AddWithValue(hash);
            await take.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return LinkResult.Ok;
    }

    /// <summary>Hisobni va unga tegishli hamma yozuvlarni butunlay o'chiradi.</summary>
    public async Task Delete(long id)
    {
        await using var connection = await _source.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        foreach (string sql in new[]
        {
            "delete from friends where from_id = $1 or to_id = $1",
            "delete from matches where first_id = $1 or second_id = $1",
            // xarid yozuvi hisobdan uzilib saqlanadi: o'sha xarid ikkinchi marta ishlatilmasin
            "update purchases set player_id = 0 where player_id = $1",
            "delete from players where id = $1"
        })
        {
            await using var command = new NpgsqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue(id);
            await command.ExecuteNonQueryAsync();
        }
        await transaction.CommitAsync();
    }

    public async Task Rename(long id, string name)
    {
        await using var command = _source.CreateCommand("update players set name = $2 where id = $1");
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(name);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Offline level mukofoti: har bir level uchun faqat birinchi marta beriladi.
    /// Level avvalgisidan katta bo'lishi kerak (eski navbat uchun 20 tagacha oraliqqa ruxsat).
    /// </summary>
    public async Task ClaimReward(long id, int level, int coins, long seq)
    {
        await using var command = _source.CreateCommand("""
            update players
            set coins = coins + (case when $2 > reward_level and $2 <= reward_level + 20 then $3 else 0 end),
                reward_level = case when $2 > reward_level and $2 <= reward_level + 20 then $2 else reward_level end,
                last_claim = greatest(last_claim, $4)
            where id = $1
            """);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(level);
        command.Parameters.AddWithValue(coins);
        command.Parameters.AddWithValue(seq);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Kunlik vazifa mukofoti: har vazifa kuniga bir marta. Sandiq faqat 4 tasi olingach,
    /// online vazifa faqat bugun online o'yin bo'lgan bo'lsa beriladi.
    /// </summary>
    public async Task<bool> ClaimQuest(long id, int quest, int day)
    {
        if (quest == Economy.QuestOnline)
        {
            await using var check = _source.CreateCommand("""
                select 1 from matches
                where (first_id = $1 or second_id = $1)
                  and (played_at at time zone 'Asia/Tashkent')::date = (now() at time zone 'Asia/Tashkent')::date
                limit 1
                """);
            check.Parameters.AddWithValue(id);
            await using var reader = await check.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return false;
        }

        int need = quest == Economy.QuestChest ? Economy.AllQuestsMask : 0;
        await using var command = _source.CreateCommand("""
            update players
            set coins = coins + $2,
                quest_mask = (case when quest_day = $3 then quest_mask else 0 end) | $4,
                quest_day = $3
            where id = $1
              and (case when quest_day = $3 then quest_mask else 0 end) & $4 = 0
              and (case when quest_day = $3 then quest_mask else 0 end) & $5 = $5
            """);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(Economy.QuestRewards[quest]);
        command.Parameters.AddWithValue(day);
        command.Parameters.AddWithValue(1 << quest);
        command.Parameters.AddWithValue(need);
        return await command.ExecuteNonQueryAsync() == 1;
    }

    /// <summary>
    /// Tanga va olmosni almashtiradi. coins/gems = telefon bilgan balans:
    /// so'rov takrorlansa, ikkinchi marta almashtirilmaydi.
    /// </summary>
    public async Task<bool> Exchange(long id, int offer, int coins, int gems)
    {
        await using var command = _source.CreateCommand("""
            update players set coins = coins + $2, gems = gems + $3
            where id = $1 and coins = $4 and gems = $5 and coins + $2 >= 0 and gems + $3 >= 0
            """);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(Economy.ExchangeCoins[offer]);
        command.Parameters.AddWithValue(Economy.ExchangeGems[offer]);
        command.Parameters.AddWithValue(coins);
        command.Parameters.AddWithValue(gems);
        return await command.ExecuteNonQueryAsync() == 1;
    }

    /// <summary>
    /// Pulga olingan olmosni qo'shadi. Bitta xarid kaliti faqat bir marta ishlaydi:
    /// yozuv va olmos bitta so'rovda, takrorlansa hech narsa qo'shilmaydi.
    /// </summary>
    public async Task AddPurchase(long id, string purchaseToken, string product, int gems, string orderId)
    {
        await using var command = _source.CreateCommand("""
            with added as (
                insert into purchases (token_hash, player_id, product, gems, order_id)
                values ($1, $2, $3, $4, $5)
                on conflict (token_hash) do nothing
                returning gems
            )
            update players set gems = players.gems + added.gems from added where players.id = $2
            """);
        command.Parameters.AddWithValue(SHA256.HashData(Encoding.UTF8.GetBytes(purchaseToken)));
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(product);
        command.Parameters.AddWithValue(gems);
        command.Parameters.AddWithValue(orderId);
        await command.ExecuteNonQueryAsync();
    }

    // ustun nomlari faqat shu ro'yxatdan olinadi (mijoz matni SQL'ga qo'shilmaydi)
    private static readonly string[] UpgradeColumns = ["speed", "start_hp", "tank", "rocket", "capacity"];

    /// <summary>Bitta daraja sotib oladi. Tekshiruv va to'lov bitta so'rovda.</summary>
    public async Task<bool> BuyUpgrade(long id, int upgrade, int level, int price)
    {
        string column = UpgradeColumns[upgrade];
        await using var command = _source.CreateCommand(
            $"update players set coins = coins - $2, {column} = {column} + 1 where id = $1 and {column} = $3 and coins >= $2");
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(price);
        command.Parameters.AddWithValue(level);
        return await command.ExecuteNonQueryAsync() == 1;
    }

    public async Task<bool> BuySkin(long id, int skin, int price, bool forGems)
    {
        string money = forGems ? "gems" : "coins";
        await using var command = _source.CreateCommand(
            $"update players set {money} = {money} - $2, skins = skins | $3 where id = $1 and skins & $3 = 0 and {money} >= $2");
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(price);
        command.Parameters.AddWithValue(1 << skin);
        return await command.ExecuteNonQueryAsync() == 1;
    }

    /// <summary>
    /// O'yin natijasi (2 yoki 4 o'yinchi): statistika, reyting va tanga bitta tranzaksiyada.
    /// places: 0 = birinchi; winner: g'olibning tartib raqami, durangda -1.
    /// Har bir o'yinchining reyting o'zgarishi va olgan tangasini shu tartibda qaytaradi.
    /// </summary>
    public async Task<(int Rating, int Coins)[]> SaveResult(long[] ids, int[] places, int winner, bool coinsAllowed)
    {
        await using var connection = await _source.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        // qatorlar id tartibida qulflanadi (ikki o'yin bir-birini kutib qotib qolmasin)
        var current = new Dictionary<long, int>();
        await using (var select = new NpgsqlCommand(
            "select id, rating from players where id = any($1) order by id for update",
            connection, transaction))
        {
            select.Parameters.AddWithValue(ids);
            await using var reader = await select.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                current[reader.GetInt64(0)] = reader.GetInt32(1);
            }
        }

        // bir juftlikning 24 soatdagi ortiqcha o'yinlari reytingga kirmaydi
        var rated = new bool[ids.Length, ids.Length];
        for (int i = 0; i < ids.Length; i++)
            for (int j = i + 1; j < ids.Length; j++)
            {
                await using var count = new NpgsqlCommand("""
                    select count(*) from matches
                    where least(first_id, second_id) = least($1::bigint, $2::bigint)
                      and greatest(first_id, second_id) = greatest($1::bigint, $2::bigint)
                      and played_at > now() - interval '24 hours'
                    """, connection, transaction);
                count.Parameters.AddWithValue(ids[i]);
                count.Parameters.AddWithValue(ids[j]);
                rated[i, j] = rated[j, i] = (long)await count.ExecuteScalarAsync() < Economy.RatedGamesPerPair;

                await using var log = new NpgsqlCommand(
                    "insert into matches (first_id, second_id, winner_id) values ($1, $2, $3)", connection, transaction);
                log.Parameters.AddWithValue(ids[i]);
                log.Parameters.AddWithValue(ids[j]);
                log.Parameters.AddWithValue(winner < 0 ? 0L : ids[winner]);
                await log.ExecuteNonQueryAsync();
            }

        int[] ratings = Economy.RatingChanges([.. ids.Select(id => current[id])], places, rated);

        var changes = new (int Rating, int Coins)[ids.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            bool fair = Enumerable.Range(0, ids.Length).All(j => j == i || rated[i, j]);
            int coins = i == winner && coinsAllowed && fair
                ? Economy.OnlineWinReward
                : 0;
            changes[i] = (ratings[i], coins);

            await using var update = new NpgsqlCommand(
                """
                update players
                set games = games + 1, wins = wins + $2, rating = rating + $3, coins = coins + $4
                where id = $1
                """,
                connection, transaction);
            update.Parameters.AddWithValue(ids[i]);
            update.Parameters.AddWithValue(i == winner ? 1 : 0);
            update.Parameters.AddWithValue(ratings[i]);
            update.Parameters.AddWithValue(coins);
            await update.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return changes;
    }

    /// <summary>
    /// Do'stlik so'rovi. U allaqachon sizga so'rov yuborgan bo'lsa, qabul qilinadi.
    /// Bunday o'yinchi yo'q bo'lsa false.
    /// </summary>
    public async Task<bool> AddFriend(long me, long other)
    {
        await using (var exists = _source.CreateCommand("select 1 from players where id = $1"))
        {
            exists.Parameters.AddWithValue(other);
            await using var reader = await exists.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return false;
        }

        await using (var accept = _source.CreateCommand(
            "update friends set accepted = true where from_id = $2 and to_id = $1"))
        {
            accept.Parameters.AddWithValue(me);
            accept.Parameters.AddWithValue(other);
            if (await accept.ExecuteNonQueryAsync() > 0) return true;
        }

        // bitta o'yinchidan javobsiz so'rovlar soni cheklangan
        await using var add = _source.CreateCommand("""
            insert into friends (from_id, to_id)
            select $1, $2 where (select count(*) from friends where from_id = $1 and not accepted) < 50
            on conflict do nothing
            """);
        add.Parameters.AddWithValue(me);
        add.Parameters.AddWithValue(other);
        await add.ExecuteNonQueryAsync();
        return true;
    }

    /// <summary>Do'stlikni o'chiradi yoki so'rovni rad etadi.</summary>
    public async Task RemoveFriend(long me, long other)
    {
        await using var command = _source.CreateCommand(
            "delete from friends where (from_id = $1 and to_id = $2) or (from_id = $2 and to_id = $1)");
        command.Parameters.AddWithValue(me);
        command.Parameters.AddWithValue(other);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<bool> AreFriends(long me, long other)
    {
        await using var command = _source.CreateCommand(
            "select 1 from friends where accepted and ((from_id = $1 and to_id = $2) or (from_id = $2 and to_id = $1))");
        command.Parameters.AddWithValue(me);
        command.Parameters.AddWithValue(other);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync();
    }

    /// <summary>Do'stlar ("f") va sizga kelgan so'rovlar ("r").</summary>
    public async Task<List<(string Kind, long Id, string Name, int Rating)>> Friends(long me)
    {
        await using var command = _source.CreateCommand("""
            select case when f.accepted then 'f' else 'r' end, p.id, p.name, p.rating
            from friends f
            join players p on p.id = case when f.from_id = $1 then f.to_id else f.from_id end
            where f.to_id = $1 or (f.from_id = $1 and f.accepted)
            order by f.accepted, p.name
            """);
        command.Parameters.AddWithValue(me);

        var list = new List<(string, long, string, int)>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            list.Add((reader.GetString(0), reader.GetInt64(1), reader.GetString(2), reader.GetInt32(3)));
        return list;
    }

    /// <summary>Eng yaxshi 20 o'yinchi va so'ragan o'yinchi. Qator: o'rin, id, ism, reyting (tab bilan).</summary>
    public async Task<string> Leaderboard(long id)
    {
        await using var command = _source.CreateCommand("""
            select place, id, name, rating from (
                select id, name, rating, row_number() over (order by rating desc, wins desc, id) as place
                from players where games > 0
            ) ranked
            where place <= 20 or id = $1
            order by place
            """);
        command.Parameters.AddWithValue(id);

        var text = new System.Text.StringBuilder();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            text.Append(reader.GetInt64(0)).Append('\t').Append(reader.GetInt64(1)).Append('\t')
                .Append(reader.GetString(2)).Append('\t').Append(reader.GetInt32(3)).Append('\n');
        return text.ToString();
    }
}
