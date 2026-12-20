using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using DiskiChallenge.Core.Rounds;

namespace DiskiChallenge.Core.Repositories;

public sealed class RoomRepository(QuizDbContext database, TimeProvider clock) : IRoomRepository
{
    public async Task<bool> TryCreateAsync(Room room, CancellationToken cancellationToken, PlayerSession? soloPlayer = null)
    {
        var now = clock.GetUtcNow();
        // Reclaim an expired code; cascading deletion removes its old player sessions.
        await database.Rooms.Where(value => value.Code == room.Code && value.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);

        database.Rooms.Add(room);
        var session = soloPlayer is null ? null : soloPlayer with
        {
            RoomId = room.Id, NormalizedNickname = soloPlayer.Nickname.ToUpperInvariant()
        };
        if (session is not null) database.Players.Add(session);
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException error) when (
            error.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Rooms_Code" })
        {
            database.Entry(room).State = EntityState.Detached;
            if (session is not null) database.Entry(session).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<JoinResult> TryJoinAsync(
        string code, PlayerSession player, int capacity, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Serialize joins to this room across API instances, including the capacity check.
        var matches = await database.Rooms
            .FromSql($"""SELECT * FROM "Rooms" WHERE "Code" = {code} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        var room = matches.SingleOrDefault();
        if (room is null || room.ExpiresAt <= clock.GetUtcNow() || room.IsSinglePlayer)
            return new(JoinStatus.RoomUnavailable);

        var normalizedNickname = player.Nickname.ToUpperInvariant();
        if (await database.Players.AnyAsync(value =>
                value.RoomId == room.Id && value.NormalizedNickname == normalizedNickname, cancellationToken))
            return new(JoinStatus.NicknameTaken);

        if (await database.Players.CountAsync(value => value.RoomId == room.Id, cancellationToken) >= capacity)
            return new(JoinStatus.RoomFull);

        database.Players.Add(player with { RoomId = room.Id, NormalizedNickname = normalizedNickname });
        await database.SaveChangesAsync(cancellationToken);
        var lobby = await SnapshotAsync(room, player.TokenHash, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(JoinStatus.Joined, lobby);
    }

    public async Task<Lobby?> GetLobbyAsync(string code, string tokenHash, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var room = await database.Rooms.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Code == code && value.ExpiresAt > now &&
            (value.HostTokenHash == tokenHash ||
             database.Players.Any(player => player.RoomId == value.Id && player.TokenHash == tokenHash)),
            cancellationToken);

        return room is null ? null : await SnapshotAsync(room, tokenHash, cancellationToken);
    }

    private async Task<Lobby> SnapshotAsync(Room room, string tokenHash, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var players = await database.Players.AsNoTracking().Where(value => value.RoomId == room.Id)
            .ToArrayAsync(cancellationToken);
        var round = await database.Rounds.AsNoTracking().Where(value => value.RoomId == room.Id)
            .OrderByDescending(value => value.GameNumber).ThenByDescending(value => value.Number).FirstOrDefaultAsync(cancellationToken);

        var gameNumber = round?.GameNumber ?? 1;
        var completedScores = await database.Guesses.AsNoTracking().Where(guess => guess.Correct &&
                database.Rounds.Any(value => value.Id == guess.RoundId &&
                    value.RoomId == room.Id && value.GameNumber == gameNumber &&
                    (value.CompletedAt != null || value.EndsAt <= now)))
            .GroupBy(guess => guess.PlayerId)
            .Select(group => new { PlayerId = group.Key, Score = group.Sum(guess => guess.Points) })
            .ToDictionaryAsync(value => value.PlayerId, value => value.Score, cancellationToken);

        var attempts = round is null ? [] : await database.Guesses.AsNoTracking()
            .Where(guess => guess.RoundId == round.Id).ToArrayAsync(cancellationToken);
        var game = round is null ? null : RoundViewFactory.Create(round, now);
        var me = players.SingleOrDefault(player => player.TokenHash == tokenHash);
        if (game is not null && me is not null)
        {
            var mine = attempts.Where(guess => guess.PlayerId == me.Id).ToArray();
            var results = await database.Rounds.AsNoTracking()
                .Where(value => value.RoomId == room.Id && value.GameNumber == gameNumber &&
                    (value.CompletedAt != null || value.EndsAt <= now))
                .OrderBy(value => value.Number)
                .Select(value => new PlayerRoundResult(value.Number,
                    database.Guesses.Any(guess => guess.RoundId == value.Id && guess.PlayerId == me.Id && guess.Correct)))
                .ToArrayAsync(cancellationToken);
            game = game with
            {
                MyProgress = new PlayerRoundProgress(mine.Length, GuessRepository.MaximumAttempts - mine.Length,
                    mine.Any(guess => guess.Correct), mine.Sum(guess => guess.Points)),
                MyRoundResults = results
            };
        }

        var ended = round is not null && round.HasEnded(now);
        var roster = players.Select(player => new LobbyPlayer(player.Id, player.Nickname,
                completedScores.GetValueOrDefault(player.Id),
                ended ? attempts.Where(guess => guess.PlayerId == player.Id).Sum(guess => guess.Points) : 0))
            .OrderByDescending(player => player.Score).ThenBy(player => player.Nickname).ThenBy(player => player.Id)
            .ToArray();
        return new(room.Id, room.Code, room.ExpiresAt, roster, now, game, room.RoundCount, room.IsSinglePlayer, room.RoundDurationSeconds);
    }
}
