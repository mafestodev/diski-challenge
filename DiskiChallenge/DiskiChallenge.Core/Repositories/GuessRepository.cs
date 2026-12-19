using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Persistence;
using DiskiChallenge.Core.Rounds;
using Microsoft.EntityFrameworkCore;

namespace DiskiChallenge.Core.Repositories;

public sealed class GuessRepository(QuizDbContext database, TimeProvider clock) : IGuessRepository
{
    public const int MaximumAttempts = 3;

    public async Task<GuessResult> SubmitAsync(
        string code, string playerTokenHash, SubmitGuessRequest request,
        DateTimeOffset receivedAt, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        // Use the same lock as round advancement, keeping validation and writes atomic.
        var matches = await database.Rooms
            .FromSql($"""SELECT * FROM "Rooms" WHERE "Code" = {code} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        var room = matches.SingleOrDefault();
        if (room is null || room.ExpiresAt <= clock.GetUtcNow())
            return new(GuessStatus.RoomUnavailable);

        var player = await database.Players.SingleOrDefaultAsync(
            value => value.RoomId == room.Id && value.TokenHash == playerTokenHash, cancellationToken);
        if (player is null) return new(GuessStatus.Forbidden);

        // Recover the exact original response even after the round ended or advanced.
        var receipt = await database.Guesses.SingleOrDefaultAsync(
            value => value.PlayerId == player.Id && value.RequestId == request.RequestId, cancellationToken);
        if (receipt is not null)
            return receipt.RoundId == request.RoundId && receipt.SelectedPlayerId == request.PlayerId
                ? Accepted(receipt, room.Id)
                : new(GuessStatus.RequestConflict);

        var round = await database.Rounds.Where(value => value.RoomId == room.Id)
            .OrderByDescending(value => value.GameNumber).ThenByDescending(value => value.Number).FirstOrDefaultAsync(cancellationToken);
        if (round is null || round.Id != request.RoundId || round.CompletedAt is not null ||
            receivedAt < round.StartsAt || receivedAt >= round.EndsAt)
            return new(GuessStatus.RoundClosed);

        var bank = QuestionBanks.Get(round.QuestionBankId);
        if (!bank.ContainsPlayer(request.PlayerId)) return new(GuessStatus.InvalidRequest);

        var previous = await database.Guesses.Where(value =>
            value.RoundId == round.Id && value.PlayerId == player.Id).ToArrayAsync(cancellationToken);
        if (previous.Any(value => value.Correct)) return new(GuessStatus.AlreadyCorrect);
        if (previous.Length >= MaximumAttempts) return new(GuessStatus.AttemptsExhausted);

        var question = bank.GetQuestion(round.QuestionId);
        var correct = question.AnswerPlayerId == request.PlayerId;
        var points = correct ? RoundScoring.PointsForCorrectGuess(round.StartsAt, round.EndsAt, receivedAt) : 0;
        var guess = new GuessSubmission(player.Id, request.RequestId, round.Id, request.PlayerId,
            previous.Length + 1, correct, points, receivedAt);
        database.Guesses.Add(guess);
        await database.SaveChangesAsync(cancellationToken);
        // The room lock serializes guesses and joins; completion and the final guess commit together.
        var now = clock.GetUtcNow();
        if (now < round.EndsAt)
        {
            var players = await database.Players.Where(value => value.RoomId == room.Id)
                .Select(value => value.Id).ToArrayAsync(cancellationToken);
            var attempts = await database.Guesses.Where(value => value.RoundId == round.Id)
                .ToArrayAsync(cancellationToken);
            if (RoundCompletion.AllPlayersFinished(round.Id, players, attempts))
            {
                round.CompletedAt = now;
                await database.SaveChangesAsync(cancellationToken);
            }
        }
        await transaction.CommitAsync(cancellationToken);
        return Accepted(guess, room.Id);
    }

    private static GuessResult Accepted(GuessSubmission guess, Guid roomId) => new(GuessStatus.Accepted,
        new GuessResponse(guess.Correct, guess.Points, guess.AttemptNumber, MaximumAttempts - guess.AttemptNumber), roomId);
}
