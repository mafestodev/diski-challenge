namespace DiskiChallenge.Core.Rounds;

public static class RoundScoring
{
    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(GameOptions.DefaultRoundDurationSeconds);

    private const int MaximumPoints = 500;
    private const int MinimumPoints = 100;

    /// <summary>
    /// Calculates points for an already validated correct guess using the default round duration.
    /// The start is inclusive and the deadline is exclusive.
    /// </summary>
    public static int PointsForCorrectGuess(DateTimeOffset startsAt, DateTimeOffset receivedAt) =>
        PointsForCorrectGuess(startsAt, startsAt + Duration, receivedAt);

    /// <summary>
    /// Calculates points for an already validated correct guess within the round's configured window.
    /// The start is inclusive and the deadline is exclusive.
    /// </summary>
    public static int PointsForCorrectGuess(DateTimeOffset startsAt, DateTimeOffset endsAt, DateTimeOffset receivedAt)
    {
        var duration = endsAt - startsAt;
        var elapsed = receivedAt - startsAt;
        if (duration <= TimeSpan.Zero || elapsed < TimeSpan.Zero || elapsed >= duration)
            return 0;

        var elapsedPenalty = (MaximumPoints - MinimumPoints) * elapsed.Ticks / duration.Ticks;
        return MaximumPoints - (int)elapsedPenalty;
    }
}
