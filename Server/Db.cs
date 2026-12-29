#nullable enable
using System.Security.Cryptography;
using System.Text;
using Npgsql;

public sealed record Profile(long Id, string Name, int Games, int Wins);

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
            )
            """);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Mehmon hisobi: token birinchi marta kelsa, yangi o'yinchi yaratiladi.</summary>
    public async Task<Profile> GetOrCreate(string token)
    {
        await using var command = _source.CreateCommand("""
            insert into players (token_hash, name) values ($1, $2)
            on conflict (token_hash) do update set token_hash = excluded.token_hash
            returning id, name, games, wins
            """);
        command.Parameters.AddWithValue(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        command.Parameters.AddWithValue("Askar" + Random.Shared.Next(1000, 10000));
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return new Profile(reader.GetInt64(0), reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3));
    }

    public async Task Rename(long id, string name)
    {
        await using var command = _source.CreateCommand("update players set name = $2 where id = $1");
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(name);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>O'yin natijasi. winnerId = null bo'lsa durang.</summary>
    public async Task SaveResult(long first, long second, long? winnerId)
    {
        await using var command = _source.CreateCommand("""
            update players
            set games = games + 1, wins = wins + (case when id = $3 then 1 else 0 end)
            where id in ($1, $2)
            """);
        command.Parameters.AddWithValue(first);
        command.Parameters.AddWithValue(second);
        command.Parameters.AddWithValue(winnerId ?? 0L);
        await command.ExecuteNonQueryAsync();
    }
}
