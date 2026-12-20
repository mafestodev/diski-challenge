namespace DiskiChallenge.Core.Rounds;

public static class QuestionBanks
{
    public const string LegacyId = "sample-v1";
    public const string PreviousReviewedId = "transfermarkt-reviewed-v1";
    public const string CurrentId = "transfermarkt-distinct-clubs-v1";
    public static QuestionBank Current { get; } = LoadBank(CurrentId, requireDistinctClubs: true);
    public static QuestionBank PreviousReviewed { get; } = LoadBank(PreviousReviewedId, requireDistinctClubs: false);
    public static QuestionBank Legacy { get; } = QuestionBank.FromSamples();

    public static QuestionBank Get(string id) => TryGet(id)
        ?? throw new InvalidDataException($"Question bank {id} is unavailable. Retain banks used by saved games.");
    public static QuestionBank? TryGet(string id) => id switch
    {
        CurrentId => Current,
        PreviousReviewedId => PreviousReviewed,
        LegacyId => Legacy,
        _ => null
    };

    private static QuestionBank LoadBank(string bankId, bool requireDistinctClubs)
    {
        using var stream = typeof(QuestionBanks).Assembly.GetManifestResourceStream(
            $"DiskiChallenge.Core.Rounds.Data.{bankId}.json")
            ?? throw new InvalidDataException($"The question bank {bankId} is missing from the application.");
        return QuestionBank.Load(stream, bankId, requireDistinctClubs);
    }
}
