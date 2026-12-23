namespace ITransitionTask4.Models;

public enum RoundOutcome
{
    Win,
    Lose,
    Draw
}

public sealed record RoundData(
    string Id,
    IReadOnlyList<string> Moves,
    string ComputerMove,
    string KeyHex,
    string HmacHex,
    long CreatedAtMs);

public sealed record RoundResult(
    RoundOutcome Outcome,
    string PlayerMove,
    string ComputerMove,
    string KeyHex,
    string HmacHex,
    long CommitTimestampMs,
    bool IsVerified);

public sealed record CommitRecord(long TimestampMs, string HmacHex);

public static class MoveRules
{
    public static string? Validate(IReadOnlyList<string>? moves)
    {
        if (moves is null || moves.Count < 3)
            return "You need at least 3 moves.";

        if (moves.Count % 2 == 0)
            return $"Moves count must be odd (currently {moves.Count}).";

        if (moves.Any(string.IsNullOrWhiteSpace))
            return "Move names cannot be empty.";

        if (moves.Select(m => m.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != moves.Count)
            return "Move names must be unique.";

        return null;
    }

    /// <summary>
    /// Standard circular rule: each move beats the preceding half of the list
    /// and loses to the following half (e.g. in Rock, Paper, Scissors:
    /// Paper beats Rock, Scissors beats Paper, Rock beats Scissors).
    /// </summary>
    public static RoundOutcome GetOutcome(int playerIndex, int computerIndex, int totalMoves)
    {
        if (playerIndex == computerIndex)
            return RoundOutcome.Draw;

        var distance = (playerIndex - computerIndex + totalMoves) % totalMoves;
        return distance <= totalMoves / 2 ? RoundOutcome.Win : RoundOutcome.Lose;
    }
}
