using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Entities;

namespace DiskiChallenge.Core.Rounds;

public static class RoundViewFactory
{
    public static GameView Create(GameRound round, DateTimeOffset now)
    {
        var bank = QuestionBanks.Get(round.QuestionBankId);
        var question = bank.GetQuestion(round.QuestionId);
        var ended = round.HasEnded(now);
        var status = ended
            ? round.Number == round.TotalRounds ? "Finished" : "BetweenRounds"
            : "Playing";

        return new GameView(status, round.TotalRounds, new RoundView(
            round.Id, round.Number, round.StartsAt, round.CompletedAt ?? round.EndsAt, question.Clues,
            ended ? bank.AnswerFor(question) : null), GameNumber: round.GameNumber, PlayerCatalogId: bank.Id);
    }
}
