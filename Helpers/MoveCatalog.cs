using System.Security.Cryptography;

namespace ITransitionTask4.Helpers;

public static class MoveCatalog
{
    public static readonly IReadOnlyList<string> DefaultMoves = ["Rock", "Paper", "Scissors"];

    private static readonly string[] NamePool =
    [
        "Osiris", "Fire", "Borg", "Nova", "Hydra", "Vortex",
        "Aegis", "Zephyr", "Titan", "Echo", "Cipher", "Ember",
        "Prism", "Phoenix", "Cobalt", "Kraken", "Pulse", "Rune",
        "Atlas", "Valkyrie", "Onyx", "Meteor", "Specter", "Lotus"
    ];

    public static string PickRandomName(IReadOnlyList<string> existing)
    {
        var unused = NamePool
            .Where(name => !existing.Contains(name, StringComparer.OrdinalIgnoreCase))
            .ToArray();

        return unused.Length > 0
            ? unused[RandomNumberGenerator.GetInt32(unused.Length)]
            : $"Move {existing.Count + 1}";
    }
}
