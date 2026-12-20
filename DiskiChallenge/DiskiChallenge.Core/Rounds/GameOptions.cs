namespace DiskiChallenge.Core.Rounds;

public static class GameOptions
{
    public const int DefaultRounds = 5;
    public const int MinimumRounds = 1;
    public static int MaximumRounds => QuestionBanks.Current.Questions.Count;
    public static bool IsValid(int count) => count >= MinimumRounds && count <= MaximumRounds;

    public const int DefaultRoundDurationSeconds = 120;
    public const int MinimumRoundDurationSeconds = 10;
    public const int MaximumRoundDurationSeconds = 180;
    public static bool IsValidDuration(int seconds) =>
        seconds >= MinimumRoundDurationSeconds && seconds <= MaximumRoundDurationSeconds;
}
