using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Repositories;
using DiskiChallenge.Core.Rounds;
using DiskiChallenge.Core.Services;
using Xunit;

namespace DiskiChallenge.UnitTests;

public sealed class GuessTests
{
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 500)]
    [InlineData(8750, 400)]
    [InlineData(17500, 300)]
    [InlineData(26250, 200)]
    [InlineData(34999, 101)]
    [InlineData(35000, 0)]
    public void ScoringUsesTheServerReceiptTimeAndExcludesTheDeadline(int elapsedMilliseconds, int expected)
    {
        var start = DateTimeOffset.Parse("2026-12-19T12:00:00Z");
        Assert.Equal(expected, RoundScoring.PointsForCorrectGuess(start, start.AddMilliseconds(elapsedMilliseconds)));
    }

    [Theory]
    [InlineData(20, 10, 300)]
    [InlineData(60, 0, 500)]
    [InlineData(60, 30, 300)]
    [InlineData(60, 60, 0)]
    public void ScoringScalesWithConfiguredRoundDuration(int durationSeconds, int elapsedSeconds, int expected)
    {
        var start = DateTimeOffset.Parse("2026-12-19T12:00:00Z");
        var end = start.AddSeconds(durationSeconds);
        Assert.Equal(expected, RoundScoring.PointsForCorrectGuess(start, end, start.AddSeconds(elapsedSeconds)));
    }

    [Fact]
    public async Task InvalidSelectionDoesNotReachPersistenceOrNotify()
    {
        var repository = new RecordingRepository();
        var notifier = new RecordingNotifier();
        var service = new SubmitGuess(repository, notifier);
        var result = await service.ExecuteAsync(" ABC123 ", "player-hash",
            new SubmitGuessRequest(Guid.NewGuid(), Guid.NewGuid(), -1), DateTimeOffset.UtcNow, default);
        Assert.Equal(GuessStatus.InvalidRequest, result.Status);
        Assert.Equal(0, repository.Calls);
        Assert.Equal(0, notifier.Calls);
    }

    [Fact]
    public async Task AcceptedGuessKeepsTrustedTimestampAndNotifiesAfterPersistence()
    {
        var repository = new RecordingRepository();
        var notifier = new RecordingNotifier();
        var service = new SubmitGuess(repository, notifier);
        var receivedAt = DateTimeOffset.Parse("2026-12-19T12:00:01Z");
        var result = await service.ExecuteAsync(" abc123 ", "player-hash",
            new SubmitGuessRequest(Guid.NewGuid(), Guid.NewGuid(), 1), receivedAt, default);

        Assert.Equal(GuessStatus.Accepted, result.Status);
        Assert.Equal(receivedAt, repository.ReceivedAt);
        Assert.Equal("ABC123", repository.Code);
        Assert.Equal(1, repository.Calls);
        Assert.Equal(1, notifier.Calls);
    }

    private sealed class RecordingRepository : IGuessRepository
    {
        public int Calls { get; private set; }
        public string? Code { get; private set; }
        public DateTimeOffset ReceivedAt { get; private set; }

        public Task<GuessResult> SubmitAsync(string code, string playerTokenHash, SubmitGuessRequest request,
            DateTimeOffset receivedAt, CancellationToken cancellationToken)
        {
            Calls++;
            Code = code;
            ReceivedAt = receivedAt;
            return Task.FromResult(new GuessResult(GuessStatus.Accepted,
                new GuessResponse(true, 489, 1, 2), Guid.NewGuid()));
        }
    }

    private sealed class RecordingNotifier : IRoomNotifier
    {
        public int Calls { get; private set; }
        public Task LobbyChangedAsync(Guid roomId) => Task.CompletedTask;
        public Task RoundStartedAsync(Guid roomId) => Task.CompletedTask;
        public Task GuessSubmittedAsync(Guid roomId)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }
}
