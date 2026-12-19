using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Repositories;
using DiskiChallenge.Core.Rounds;
using DiskiChallenge.Core.Services;
using Xunit;

namespace DiskiChallenge.UnitTests;

public sealed class RoundTests
{
    [Fact]
    public void ActiveRoundHasAllFourCluesAndHidesTheAnswerUntilTheDeadline()
    {
        var start = DateTimeOffset.Parse("2026-12-19T12:00:00Z");
        var round = new GameRound(Guid.NewGuid(), Guid.NewGuid(), 1,
            SampleQuestions.All[0].Id, start, start + RoundScoring.Duration);

        var active = RoundViewFactory.Create(round, round.EndsAt.AddMilliseconds(-1));
        Assert.Equal("Playing", active.Status);
        Assert.Equal(4, active.Round.Clues.Count);
        Assert.Null(active.Round.Answer);

        var ended = RoundViewFactory.Create(round, round.EndsAt);
        Assert.Equal("BetweenRounds", ended.Status);
        Assert.Equal("Lionel Messi", ended.Round.Answer);
    }

    [Fact]
    public void LastRoundFinishesTheGameOnlyAfterItsDeadline()
    {
        var start = DateTimeOffset.UtcNow;
        var round = new GameRound(Guid.NewGuid(), Guid.NewGuid(), 3,
            SampleQuestions.All[2].Id, start, start + RoundScoring.Duration);
        Assert.Equal("Playing", RoundViewFactory.Create(round, start).Status);
        Assert.Equal("Finished", RoundViewFactory.Create(round, round.EndsAt).Status);
    }

    [Theory]
    [InlineData(StartRoundStatus.Started, 1)]
    [InlineData(StartRoundStatus.Forbidden, 0)]
    [InlineData(StartRoundStatus.RoundInProgress, 0)]
    [InlineData(StartRoundStatus.StaleRound, 0)]
    public async Task OnlyCommittedRoundStartsNotifyClients(StartRoundStatus status, int expectedNotifications)
    {
        var roomId = Guid.NewGuid();
        var notifier = new RecordingNotifier();
        var service = new StartRound(new RoundRepositoryStub(new(status, roomId)), notifier);

        var result = await service.ExecuteAsync(" ABC123 ", "host-hash", null, default);
        Assert.Equal(status, result.Status);
        Assert.Equal(expectedNotifications, notifier.Rooms.Count);
        if (expectedNotifications == 1) Assert.Equal(roomId, notifier.Rooms[0]);
    }

    private sealed class RoundRepositoryStub(StartRoundResult result) : IRoundRepository
    {
        public Task<ReplayResult> ReplayAsync(
            string code, string hostTokenHash, Guid finishedRoundId, CancellationToken cancellationToken, int? roundCount = null, int? roundDurationSeconds = null) =>
            throw new NotSupportedException();

        public Task<StartRoundResult> StartAsync(
            string code, string hostTokenHash, Guid? previousRoundId, CancellationToken cancellationToken)
        {
            Assert.Equal("ABC123", code);
            return Task.FromResult(result);
        }
    }

    private sealed class RecordingNotifier : IRoomNotifier
    {
        public List<Guid> Rooms { get; } = [];
        public Task GuessSubmittedAsync(Guid roomId) => Task.CompletedTask;

        public Task LobbyChangedAsync(Guid roomId) => Task.CompletedTask;
        public Task RoundStartedAsync(Guid roomId)
        {
            Rooms.Add(roomId);
            return Task.CompletedTask;
        }
    }
}
