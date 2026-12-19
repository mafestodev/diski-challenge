namespace DiskiChallenge.Core.Rounds;

public static class QuestionSelection
{
    public static QuizQuestion Choose(QuestionBank bank, IReadOnlyCollection<string> usedThisGame,
        IReadOnlyCollection<string> seenInRoom)
    {
        var used = usedThisGame.ToHashSet(StringComparer.Ordinal);
        var available = bank.Questions.Where(q => !used.Contains(q.Id)).ToArray();
        if (available.Length == 0) throw new InvalidOperationException("There are no unused questions in this game.");
        var seen = seenInRoom.ToHashSet(StringComparer.Ordinal);
        var fresh = available.Where(q => !seen.Contains(q.Id)).ToArray();
        var pool = fresh.Length > 0 ? fresh : available;
        return pool[Random.Shared.Next(pool.Length)];
    }
}
