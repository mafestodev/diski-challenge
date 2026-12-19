namespace DiskiChallenge.Core.Rounds;

public static class QuestionBanks
{
    public const string LegacyId = "sample-v1";
    public const string CurrentId = "transfermarkt-reviewed-v1";
    public static QuestionBank Current { get; } = LoadCurrent();
    public static QuestionBank Legacy { get; } = QuestionBank.FromSamples();

    public static QuestionBank Get(string id) => TryGet(id)
        ?? throw new InvalidDataException($"Question bank {id} is unavailable. Retain banks used by saved games.");
    public static QuestionBank? TryGet(string id) => id switch
    {
        CurrentId => Current,
        LegacyId => Legacy,
        _ => null
    };

    private static QuestionBank LoadCurrent()
    {
        using var stream = typeof(QuestionBanks).Assembly.GetManifestResourceStream(
            "DiskiChallenge.Core.Rounds.Data.transfermarkt-reviewed-v1.json")
            ?? throw new InvalidDataException("The reviewed question bank is missing from the application.");
        return QuestionBank.Load(stream, CurrentId);
    }
}
