using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Persistence;
using DiskiChallenge.Core.Rounds;
using Microsoft.EntityFrameworkCore;

namespace DiskiChallenge.Core.Repositories;

public sealed class RoundRepository(QuizDbContext database, TimeProvider clock) : IRoundRepository
{
    public async Task<StartRoundResult> StartAsync(
        string code, string hostTokenHash, Guid? previousRoundId, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        // Joining and starting both lock this row, giving the room one consistent transition.
        var matches = await database.Rooms
            .FromSql($"""SELECT * FROM "Rooms" WHERE "Code" = {code} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        var room = matches.SingleOrDefault();
        var now = clock.GetUtcNow();
        if (room is null || room.ExpiresAt <= now)
            return new(StartRoundStatus.RoomUnavailable);
        if (room.HostTokenHash != hostTokenHash)
            return new(StartRoundStatus.Forbidden);
        if (!await database.Players.AnyAsync(player => player.RoomId == room.Id, cancellationToken))
            return new(StartRoundStatus.NoPlayers);

        var latest = await database.Rounds.Where(round => round.RoomId == room.Id)
            .OrderByDescending(round => round.GameNumber).ThenByDescending(round => round.Number).FirstOrDefaultAsync(cancellationToken);
        if (previousRoundId is null && latest is not null)
            return new(StartRoundStatus.AlreadyStarted);
        if (previousRoundId is not null && latest?.Id != previousRoundId)
            return new(StartRoundStatus.StaleRound);
        if (latest is not null && !latest.HasEnded(now))
            return new(StartRoundStatus.RoundInProgress);

        var number = (latest?.Number ?? 0) + 1;
        var totalRounds = latest?.TotalRounds ?? room.RoundCount;
        if (number > totalRounds)
            return new(StartRoundStatus.GameComplete);

        var bank = latest is null ? QuestionBanks.Current : QuestionBanks.Get(latest.QuestionBankId);
        var history = await database.Rounds.Where(r => r.RoomId == room.Id && r.QuestionBankId == bank.Id)
            .Select(r => new { r.QuestionId, r.GameNumber }).ToArrayAsync(cancellationToken);
        var question = bank.Id == QuestionBanks.LegacyId
            ? bank.Questions[number - 1]
            : QuestionSelection.Choose(bank,
                history.Where(r => r.GameNumber == (latest?.GameNumber ?? 1)).Select(r => r.QuestionId).ToArray(),
                history.Select(r => r.QuestionId).ToArray());
        var next = new GameRound(Guid.NewGuid(), room.Id, number, question.Id, now, now + TimeSpan.FromSeconds(room.RoundDurationSeconds))
        {
            QuestionBankId = bank.Id,
            TotalRounds = totalRounds,
            GameNumber = latest?.GameNumber ?? 1
        };
        database.Rounds.Add(next);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(StartRoundStatus.Started, room.Id);
    }

    public async Task<ReplayResult> ReplayAsync(
        string code, string hostTokenHash, Guid finishedRoundId, CancellationToken cancellationToken, int? roundCount = null, int? roundDurationSeconds = null)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var matches = await database.Rooms
            .FromSql($"""SELECT * FROM "Rooms" WHERE "Code" = {code} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        var room = matches.SingleOrDefault();
        var now = clock.GetUtcNow();
        if (room is null || room.ExpiresAt <= now)
            return new(ReplayStatus.RoomUnavailable);
        if (room.HostTokenHash != hostTokenHash)
            return new(ReplayStatus.Forbidden);

        var latest = await database.Rounds.Where(round => round.RoomId == room.Id)
            .OrderByDescending(round => round.GameNumber).ThenByDescending(round => round.Number)
            .FirstOrDefaultAsync(cancellationToken);
        if (latest is null || latest.Number != latest.TotalRounds || !latest.HasEnded(now))
            return new(ReplayStatus.NotFinished);
        if (latest.Id != finishedRoundId)
            return new(ReplayStatus.StaleGame);
        if (!await database.Players.AnyAsync(player => player.RoomId == room.Id, cancellationToken))
            return new(ReplayStatus.NoPlayers);

        var selectedCount = roundCount ?? room.RoundCount;
        if (!GameOptions.IsValid(selectedCount)) return new(ReplayStatus.InvalidRoundCount);
        var selectedDuration = roundDurationSeconds ?? room.RoundDurationSeconds;
        if (!GameOptions.IsValidDuration(selectedDuration)) return new(ReplayStatus.InvalidRoundDuration);
        room.RoundCount = selectedCount;
        room.RoundDurationSeconds = selectedDuration;
        var bank = QuestionBanks.Current;
        var seen = await database.Rounds.Where(r => r.RoomId == room.Id && r.QuestionBankId == bank.Id)
            .Select(r => r.QuestionId).ToArrayAsync(cancellationToken);
        var question = QuestionSelection.Choose(bank, [], seen);
        var first = new GameRound(Guid.NewGuid(), room.Id, 1, question.Id,
            now, now + TimeSpan.FromSeconds(selectedDuration)) { GameNumber = latest.GameNumber + 1, TotalRounds = selectedCount, QuestionBankId = bank.Id };
        database.Rounds.Add(first);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(ReplayStatus.Started, room.Id);
    }
}
