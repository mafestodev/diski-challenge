using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Repositories;
using DiskiChallenge.Core.Rounds;
using DiskiChallenge.Core.Services;
using Xunit;

namespace DiskiChallenge.UnitTests;

public sealed class ReplayTests
{
    [Theory]
    [InlineData(ReplayStatus.Started, 1)]
    [InlineData(ReplayStatus.Forbidden, 0)]
    [InlineData(ReplayStatus.NotFinished, 0)]
    [InlineData(ReplayStatus.StaleGame, 0)]
    public async Task ReplayNormalizesCodeAndOnlyNotifiesAfterSuccess(ReplayStatus status, int expectedNotifications)
    {
        var roomId = Guid.NewGuid();
        var previous = Guid.NewGuid();
        var repository = new ReplayRepositoryStub(new(status, roomId));
        var notifier = new RecordingNotifier();
        var service = new ReplayGame(repository, notifier);
        var result = await service.ExecuteAsync(" abc123 ", "host-hash", previous, default);
        Assert.Equal(status, result.Status);
        Assert.Equal(previous, repository.PreviousRoundId);
        Assert.Equal("ABC123", repository.Code);
        Assert.Equal(expectedNotifications, notifier.Rooms.Count);
        if (expectedNotifications == 1) Assert.Equal(roomId, notifier.Rooms[0]);
    }

    [Fact]
    public async Task MissingFinishedRoundDoesNotReachPersistence()
    {
        var repository = new ReplayRepositoryStub(new(ReplayStatus.Started, Guid.NewGuid()));
        var result = await new ReplayGame(repository, new RecordingNotifier())
            .ExecuteAsync("ABC123", "host-hash", Guid.Empty, default);
        Assert.Equal(ReplayStatus.StaleGame, result.Status);
        Assert.Null(repository.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task InvalidReplayCountDoesNotReachPersistenceOrNotify(int count)
    {
        var repository = new ReplayRepositoryStub(new(ReplayStatus.Started, Guid.NewGuid()));
        var notifier = new RecordingNotifier();
        var result = await new ReplayGame(repository, notifier)
            .ExecuteAsync("ABC123", "host-hash", Guid.NewGuid(), default, count);
        Assert.Equal(ReplayStatus.InvalidRoundCount, result.Status);
        Assert.Null(repository.Code);
        Assert.Empty(notifier.Rooms);
    }

    [Fact]
    public async Task ReplayPassesNewRoundSelectionToPersistence()
    {
        var repository = new ReplayRepositoryStub(new(ReplayStatus.Started, Guid.NewGuid()));
        await new ReplayGame(repository, new RecordingNotifier())
            .ExecuteAsync("ABC123", "host-hash", Guid.NewGuid(), default, 2);
        Assert.Equal(2, repository.RoundCount);
    }

    [Fact]
    public void SnapshotIdentifiesTheCurrentGameAfterReplay()
    {
        var start = DateTimeOffset.Parse("2026-12-19T12:00:00Z");
        var round = new GameRound(Guid.NewGuid(), Guid.NewGuid(), 1,
            SampleQuestions.All[0].Id, start, start + RoundScoring.Duration) { GameNumber = 2 };
        var view = RoundViewFactory.Create(round, start);
        Assert.Equal(2, view.GameNumber);
        Assert.Equal(1, view.Round.Number);
        Assert.Equal("Playing", view.Status);
        Assert.Null(view.Round.Answer);
    }

    private sealed class ReplayRepositoryStub(ReplayResult result) : IRoundRepository
    {
        public Guid PreviousRoundId { get; private set; }
        public string? Code { get; private set; }
        public int? RoundCount { get; private set; }
        public int? RoundDurationSeconds { get; private set; }
        public Task<StartRoundResult> StartAsync(
            string code, string hostTokenHash, Guid? previousRoundId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<ReplayResult> ReplayAsync(
            string code, string hostTokenHash, Guid finishedRoundId, CancellationToken cancellationToken, int? roundCount = null, int? roundDurationSeconds = null)
        {
            Code = code;
            RoundCount = roundCount;
            RoundDurationSeconds = roundDurationSeconds;
            PreviousRoundId = finishedRoundId;
            return Task.FromResult(result);
        }
    }

    private sealed class RecordingNotifier : IRoomNotifier
    {
        public List<Guid> Rooms { get; } = [];
        public Task LobbyChangedAsync(Guid roomId) => Task.CompletedTask;
        public Task GuessSubmittedAsync(Guid roomId) => Task.CompletedTask;
        public Task RoundStartedAsync(Guid roomId)
        {
            Rooms.Add(roomId);
            return Task.CompletedTask;
        }
    }
}
