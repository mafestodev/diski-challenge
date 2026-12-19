using DiskiChallenge.Core.Contracts;

namespace DiskiChallenge.Core.Rounds;

public sealed record SampleQuestion(string Id, int AnswerPlayerId, IReadOnlyList<TeammateClue> Clues)
{
    public string Answer => SamplePlayers.All.Single(player => player.Id == AnswerPlayerId).Name;
}

public static class SampleQuestions
{
    // Stable IDs keep saved rounds tied to the same sample question across restarts.
    public static IReadOnlyList<SampleQuestion> All { get; } = Array.AsReadOnly(new[]
    {
        new SampleQuestion("sample-messi-v1", 1, Array.AsReadOnly(new[]
        {
            new TeammateClue("Pedro", "Barcelona"),
            new TeammateClue("Sergio Busquets", "Barcelona"),
            new TeammateClue("Andrés Iniesta", "Barcelona"),
            new TeammateClue("Ángel Di María", "Paris Saint-Germain")
        })),
        new SampleQuestion("sample-ronaldo-v1", 2, Array.AsReadOnly(new[]
        {
            new TeammateClue("Paul Scholes", "Manchester United"),
            new TeammateClue("Wayne Rooney", "Manchester United"),
            new TeammateClue("Karim Benzema", "Real Madrid"),
            new TeammateClue("Luka Modrić", "Real Madrid")
        })),
        new SampleQuestion("sample-neymar-v1", 3, Array.AsReadOnly(new[]
        {
            new TeammateClue("Thiago Silva", "Paris Saint-Germain"),
            new TeammateClue("Edinson Cavani", "Paris Saint-Germain"),
            new TeammateClue("Luis Suárez", "Barcelona"),
            new TeammateClue("Andrés Iniesta", "Barcelona")
        })),
        new SampleQuestion("sample-di-maria-v1", 16, Array.AsReadOnly(new[]
        {
            new TeammateClue("Cristiano Ronaldo", "Real Madrid"),
            new TeammateClue("Wayne Rooney", "Manchester United"),
            new TeammateClue("Neymar", "Paris Saint-Germain"),
            new TeammateClue("Lionel Messi", "Paris Saint-Germain")
        })),
        new SampleQuestion("sample-ibrahimovic-v1", 10, Array.AsReadOnly(new[]
        {
            new TeammateClue("Wayne Rooney", "Manchester United"),
            new TeammateClue("Marquinhos", "Paris Saint-Germain"),
            new TeammateClue("Gianluigi Donnarumma", "AC Milan"),
            new TeammateClue("Christopher Nkunku", "Paris Saint-Germain")
        }))
    });
}
