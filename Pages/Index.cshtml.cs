using System.Security.Cryptography;
using System.Text.Json;
using ITransitionTask4.Helpers;
using ITransitionTask4.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;

namespace ITransitionTask4.Pages;

public class IndexModel(IMemoryCache cache) : PageModel
{
    private const int MaxCommitHistory = 20;

    [BindProperty]
    public string MovesJson { get; set; } = JsonSerializer.Serialize(MoveCatalog.DefaultMoves);

    [BindProperty]
    public string CommitsJson { get; set; } = "[]";

    [BindProperty]
    public string RoundId { get; set; } = "";

    public IReadOnlyList<string> Moves { get; private set; } = MoveCatalog.DefaultMoves;
    public IReadOnlyList<CommitRecord> Commits { get; private set; } = [];
    public RoundResult? LastResult { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? MoveWarning => MoveRules.Validate(Moves);
    public bool CanPlay => !string.IsNullOrEmpty(RoundId) && MoveWarning is null;

    public static string FormatDate(long timestampMs) =>
        DateTimeOffset.FromUnixTimeMilliseconds(timestampMs).ToString("MMMM d, yyyy. HH:mm:ss");

    public void OnGet()
    {
        Moves = MoveCatalog.DefaultMoves;
        StartRound(Moves, []);
    }

    public IActionResult OnPostAddMove()
    {
        var moves = DeserializeList<string>(MovesJson);
        moves.Add(MoveCatalog.PickRandomName(moves));
        return SaveMovesAndCommit(moves);
    }

    public IActionResult OnPostRemoveMove(int index)
    {
        var moves = DeserializeList<string>(MovesJson);
        if (index >= 0 && index < moves.Count)
            moves.RemoveAt(index);
        return SaveMovesAndCommit(moves);
    }

    public IActionResult OnPostSaveMoves()
    {
        var submitted = DeserializeList<string>(MovesJson)
            .Select(m => m.Trim())
            .ToList();
        return SaveMovesAndCommit(submitted);
    }

    private IActionResult SaveMovesAndCommit(List<string> moves)
    {
        var history = DeserializeList<CommitRecord>(CommitsJson);
        Moves = moves;
        Commits = history;

        if (MoveRules.Validate(moves) is not null)
        {
            RoundId = "";
            MovesJson = JsonSerializer.Serialize(moves);
            return Page();
        }

        StartRound(moves, history);
        return Page();
    }

    public IActionResult OnPostPlay(string move)
    {
        var moves = DeserializeList<string>(MovesJson);
        var history = DeserializeList<CommitRecord>(CommitsJson);

        if (MoveRules.Validate(moves) is not null)
            return SaveMovesAndCommit(moves);

        var round = cache.TakeRound(RoundId);
        if (round is null)
        {
            ErrorMessage = "This round expired or was already played. A new commitment has been generated.";
            StartRound(moves, history);
            return Page();
        }

        var playerIndex = moves.IndexOf(move);
        var computerIndex = moves.IndexOf(round.ComputerMove);
        if (playerIndex < 0 || computerIndex < 0)
        {
            ErrorMessage = "Move mismatch. Please pick a move from the current round.";
            StartRound(moves, history);
            return Page();
        }

        var outcome = MoveRules.GetOutcome(playerIndex, computerIndex, moves.Count);
        var verified = Hmac.Verify(round.KeyHex, round.ComputerMove, round.CreatedAtMs, round.HmacHex);

        LastResult = new RoundResult(
            outcome,
            move,
            round.ComputerMove,
            round.KeyHex,
            round.HmacHex,
            round.CreatedAtMs,
            verified);

        StartRound(moves, history);
        return Page();
    }

    private void StartRound(IReadOnlyList<string> moves, List<CommitRecord> history)
    {
        Moves = moves;
        MovesJson = JsonSerializer.Serialize(moves);

        var timestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var computerMove = moves[RandomNumberGenerator.GetInt32(moves.Count)];
        var (keyHex, hmacHex) = Hmac.CreateCommitment(computerMove, timestampMs);
        var roundId = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));

        cache.SaveRound(new RoundData(roundId, moves, computerMove, keyHex, hmacHex, timestampMs));
        RoundId = roundId;

        history.Add(new CommitRecord(timestampMs, hmacHex));
        if (history.Count > MaxCommitHistory)
            history.RemoveRange(0, history.Count - MaxCommitHistory);

        Commits = history;
        CommitsJson = JsonSerializer.Serialize(history);
    }

    private static List<T> DeserializeList<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            return JsonSerializer.Deserialize<List<T>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
