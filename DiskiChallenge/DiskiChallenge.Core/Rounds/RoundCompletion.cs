using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Repositories;

namespace DiskiChallenge.Core.Rounds;

public static class RoundCompletion
{
    public static bool AllPlayersFinished(Guid roundId, IReadOnlyCollection<Guid> playerIds,
        IEnumerable<GuessSubmission> guesses)
    {
        var attempts = guesses.Where(guess => guess.RoundId == roundId)
            .GroupBy(guess => guess.PlayerId).ToDictionary(group => group.Key, group => group.ToArray());
        return playerIds.Count > 0 && playerIds.All(id => attempts.TryGetValue(id, out var mine) &&
            (mine.Any(guess => guess.Correct) || mine.Length >= GuessRepository.MaximumAttempts));
    }
}
