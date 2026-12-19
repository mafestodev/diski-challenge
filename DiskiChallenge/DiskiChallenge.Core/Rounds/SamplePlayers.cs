using DiskiChallenge.Core.Contracts;

namespace DiskiChallenge.Core.Rounds;

public static class SamplePlayers
{
    public static IReadOnlyList<PlayerOption> All { get; } = Array.AsReadOnly(new[]
    {
        new PlayerOption(1, "Lionel Messi"),
        new PlayerOption(2, "Cristiano Ronaldo"),
        new PlayerOption(3, "Neymar"),
        new PlayerOption(4, "Luis Suárez"),
        new PlayerOption(5, "Kylian Mbappé"),
        new PlayerOption(6, "Karim Benzema"),
        new PlayerOption(7, "Andrés Iniesta"),
        new PlayerOption(8, "Luka Modrić"),
        new PlayerOption(9, "Wayne Rooney"),
        new PlayerOption(10, "Zlatan Ibrahimović"),
        new PlayerOption(11, "Robert Lewandowski"),
        new PlayerOption(12, "Ronaldinho"),
        new PlayerOption(13, "Thierry Henry"),
        new PlayerOption(14, "Kaká"),
        new PlayerOption(15, "Mesut Özil"),
        new PlayerOption(16, "Ángel Di María"),
        new PlayerOption(17, "Harry Kane"),
        new PlayerOption(18, "Erling Haaland"),
        new PlayerOption(19, "Mohamed Salah"),
        new PlayerOption(20, "Sergio Busquets")
    });
}
