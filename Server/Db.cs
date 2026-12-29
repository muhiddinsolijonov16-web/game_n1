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
            alter table players add column if not exists skins integer not null default 15;
            alter table players add column if not exists last_claim bigint not null default 0;
            alter table players add column if not exists reward_clock timestamptz not null default 'epoch';
            alter table players add column if not exists rating integer not null default 1000;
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
            )
            """);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Mehmon hisobi: token birinchi marta kelsa, yangi o'yinchi yaratiladi.</summary>
    public async Task<ProfileState> GetOrCreate(string token)
    {
        await using var command = _source.CreateCommand("""
            insert into players (token_hash, name) values ($1, $2)
            on conflict (token_hash) do update set token_hash = excluded.token_hash
            returning id, name, games, wins, coins, gems, speed, start_hp, tank, rocket, skins, last_claim, rating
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
            Levels = [reader.GetInt32(6), reader.GetInt32(7), reader.GetInt32(8), reader.GetInt32(9)],
            Skins = reader.GetInt32(10),
            LastClaim = reader.GetInt64(11),
            Rating = reader.GetInt32(12)
        };
    }

    public async Task Rename(long id, string name)
    {
        await using var command = _source.CreateCommand("update players set name = $2 where id = $1");
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(name);
        await command.ExecuteNonQueryAsync();
    }

    // bitta mukofot 20 soniyada "to'planadi", ko'pi bilan 10 tasi yig'ilib turadi
    private const string Clock = "greatest(reward_clock, now() - interval '200 seconds')";

    /// <summary>
    /// Offline level mukofoti. seq telefondagi tartib raqami: qayta yuborilsa, ikki marta qo'shilmaydi.
    /// Juda tez so'ralsa false qaytaradi.
    /// </summary>
    public async Task<bool> ClaimReward(long id, int coins, long seq)
    {
        await using var command = _source.CreateCommand($"""
            update players
            set coins = coins + $2, last_claim = $3, reward_clock = {Clock} + interval '20 seconds'
            where id = $1 and last_claim < $3 and {Clock} <= now() - interval '20 seconds'
            """);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(coins);
        command.Parameters.AddWithValue(seq);
        return await command.ExecuteNonQueryAsync() == 1;
    }

    // ustun nomlari faqat shu ro'yxatdan olinadi (mijoz matni SQL'ga qo'shilmaydi)
    private static readonly string[] UpgradeColumns = ["speed", "start_hp", "tank", "rocket"];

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
    /// O'yin natijasi: statistika, reyting (Elo) va tanga bitta so'rovda. winnerId = null bo'lsa durang.
    /// Har bir o'yinchining reyting o'zgarishi va olgan tangasini qaytaradi.
    /// </summary>
    public async Task<Dictionary<long, (int Rating, int Coins)>> SaveResult(long first, long second, long? winnerId)
    {
        await using var command = _source.CreateCommand($"""
            with rated as (
                select count(*) < {Economy.RatedGamesPerPair} as ok from matches
                where least(first_id, second_id) = least($1::bigint, $2::bigint)
                  and greatest(first_id, second_id) = greatest($1::bigint, $2::bigint)
                  and played_at > now() - interval '24 hours'
            ), logged as (
                insert into matches (first_id, second_id, winner_id) values ($1, $2, $3)
            ), old as (
                select id, rating from players where id in ($1, $2) for update
            ), change as (
                select me.id,
                    case when rated.ok then greatest(-me.rating, round({Economy.RatingK} * (
                        (case when $3 = 0 then 0.5 when me.id = $3 then 1 else 0 end)
                        - 1 / (1 + power(10, (other.rating - me.rating) / 400.0))))::int) else 0 end as rating,
                    case when rated.ok and me.id = $3 then $4::int else 0 end as coins
                from old me join old other on other.id <> me.id cross join rated
            )
            update players p
            set games = p.games + 1, wins = p.wins + (case when p.id = $3 then 1 else 0 end),
                rating = p.rating + change.rating, coins = p.coins + change.coins
            from change where p.id = change.id
            returning p.id, change.rating, change.coins
            """);
        command.Parameters.AddWithValue(first);
        command.Parameters.AddWithValue(second);
        command.Parameters.AddWithValue(winnerId ?? 0L);
        command.Parameters.AddWithValue(Economy.OnlineWinReward);

        var changes = new Dictionary<long, (int Rating, int Coins)>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            changes[reader.GetInt64(0)] = (reader.GetInt32(1), reader.GetInt32(2));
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
