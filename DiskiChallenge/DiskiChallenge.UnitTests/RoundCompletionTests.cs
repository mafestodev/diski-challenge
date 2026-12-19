using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Rounds;
using Xunit;

namespace DiskiChallenge.UnitTests;

public sealed class RoundCompletionTests
{
    private readonly Guid _round = Guid.NewGuid();
    private readonly Guid _first = Guid.NewGuid();
    private readonly Guid _second = Guid.NewGuid();
    private GuessSubmission Guess(Guid player, int attempt, bool correct = false, Guid? round = null) =>
        new(player, Guid.NewGuid(), round ?? _round, 342229, attempt, correct, correct ? 400 : 0, DateTimeOffset.UtcNow);

    [Fact]
    public void EmptyRoomOrMissingAnswersDoNotCompleteARound()
    {
        Assert.False(RoundCompletion.AllPlayersFinished(_round, [], []));
        Assert.False(RoundCompletion.AllPlayersFinished(_round, [_first, _second], [Guess(_first, 1, true)]));
    }

    [Fact]
    public void OneWrongGuessEachKeepsTheRoundOpen()
    {
        Assert.False(RoundCompletion.AllPlayersFinished(_round, [_first, _second],
            [Guess(_first, 1), Guess(_second, 1)]));
    }

    [Fact]
    public void EveryoneCorrectCompletesTheRound()
    {
        Assert.True(RoundCompletion.AllPlayersFinished(_round, [_first, _second],
            [Guess(_first, 1), Guess(_first, 2, true), Guess(_second, 1, true)]));
    }

    [Fact]
    public void CorrectAndExhaustedPlayersBothCountAsFinished()
    {
        Assert.True(RoundCompletion.AllPlayersFinished(_round, [_first, _second],
            [Guess(_first, 1, true), Guess(_second, 1), Guess(_second, 2), Guess(_second, 3)]));
        Assert.False(RoundCompletion.AllPlayersFinished(_round, [_first, _second],
            [Guess(_first, 1, true), Guess(_second, 1), Guess(_second, 2)]));
    }

    [Fact]
    public void EveryoneExhaustingTheirGuessesAlsoCompletesTheRound()
    {
        var guesses = new[] { _first, _second }.SelectMany(player =>
            Enumerable.Range(1, 3).Select(attempt => Guess(player, attempt)));
        Assert.True(RoundCompletion.AllPlayersFinished(_round, [_first, _second], guesses));
    }

    [Fact]
    public void PreviousRoundsCannotCompleteTheCurrentOne()
    {
        Assert.False(RoundCompletion.AllPlayersFinished(_round, [_first, _second],
            [Guess(_first, 1, true), Guess(_second, 1, true, Guid.NewGuid())]));
    }

    [Theory]
    [InlineData(1, "BetweenRounds")]
    [InlineData(3, "Finished")]
    public void PersistedEarlyCompletionRevealsAnswerAndStopsPublicTimer(int number, string expectedStatus)
    {
        var start = DateTimeOffset.UtcNow;
        var round = new GameRound(Guid.NewGuid(), Guid.NewGuid(), number,
            SampleQuestions.All[number - 1].Id, start, start.AddSeconds(35)) { CompletedAt = start.AddSeconds(10) };
        var view = RoundViewFactory.Create(round, start.AddSeconds(10));
        Assert.Equal(expectedStatus, view.Status);
        Assert.Equal(round.CompletedAt, view.Round.EndsAt);
        Assert.NotNull(view.Round.Answer);
        Assert.Equal(start.AddSeconds(35), round.EndsAt); // Original deadline retained for history.
        Assert.Equal(386, RoundScoring.PointsForCorrectGuess(start, start.AddSeconds(10)));
    }
}
