using System.Collections.Frozen;
using System.Text.Json;
using DiskiChallenge.Core.Contracts;

namespace DiskiChallenge.Core.Rounds;

public sealed record QuizQuestion(string Id, int AnswerPlayerId, IReadOnlyList<TeammateClue> Clues);

// Immutable after loading. Public round views contain clues, never the answer ID.
public sealed class QuestionBank
{
    public string Id { get; }
    public IReadOnlyList<QuizQuestion> Questions { get; }
    public IReadOnlyList<PlayerOption> Players { get; }
    private readonly FrozenDictionary<string, QuizQuestion> _questions;
    private readonly FrozenDictionary<int, PlayerOption> _players;

    private QuestionBank(string id, QuizQuestion[] questions, PlayerOption[] players)
    {
        if (string.IsNullOrWhiteSpace(id) || questions.Length == 0 || players.Length == 0 ||
            questions.Any(q => string.IsNullOrWhiteSpace(q.Id) || q.Id.Length > 64) ||
            questions.Select(q => q.Id).Distinct().Count() != questions.Length ||
            players.Select(p => p.Id).Distinct().Count() != players.Length ||
            players.Any(p => p.Id <= 0 || string.IsNullOrWhiteSpace(p.Name) || string.IsNullOrWhiteSpace(p.DisplayLabel)))
            throw new InvalidDataException("Invalid question bank identifiers or player catalogue.");
        Id = id;
        Questions = Array.AsReadOnly(questions);
        Players = Array.AsReadOnly(players);
        _questions = questions.ToFrozenDictionary(q => q.Id, StringComparer.Ordinal);
        _players = players.ToFrozenDictionary(p => p.Id);
        if (questions.Any(q => !_players.ContainsKey(q.AnswerPlayerId) || q.Clues.Count != 4 ||
            q.Clues.Any(c => string.IsNullOrWhiteSpace(c.Player) || string.IsNullOrWhiteSpace(c.Club))))
            throw new InvalidDataException("Questions must have a catalogue answer and four nonempty clues.");
    }

    public QuizQuestion GetQuestion(string id) => _questions.TryGetValue(id, out var question)
        ? question : throw new InvalidDataException($"Question {id} is unavailable in bank {Id}.");
    public bool ContainsPlayer(int playerId) => _players.ContainsKey(playerId);
    public string AnswerFor(QuizQuestion question) => _players[question.AnswerPlayerId].DisplayLabel;

    public static QuestionBank Load(Stream stream, string expectedId, bool requireDistinctClubs = false)
    {
        var document = JsonSerializer.Deserialize<BankDocument>(stream, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException("Question bank is empty.");
        if (document.SchemaVersion != 1 || document.Id != expectedId || document.Questions is null || document.Players is null)
            throw new InvalidDataException("Unsupported question bank version.");
        var catalogueIds = document.Players.Select(p => p.Id).ToHashSet();
        foreach (var question in document.Questions)
        {
            if (question.Clues is null || question.Clues.Length != 4 ||
                question.Clues.Select(c => c.PlayerId).Distinct().Count() != 4 ||
                question.Clues.Any(c => c.PlayerId == question.AnswerPlayerId || !catalogueIds.Contains(c.PlayerId) ||
                    c.ClubId <= 0 || string.IsNullOrWhiteSpace(c.EvidenceId)))
                throw new InvalidDataException("A reviewed question has invalid clue identities or evidence references.");
            if (requireDistinctClubs && question.Clues.Select(c => c.ClubId).Distinct().Count() != 4)
                throw new InvalidDataException("A question must have four distinct clubs.");
        }
        return new QuestionBank(document.Id,
            document.Questions.Select(q => new QuizQuestion(q.Id, q.AnswerPlayerId,
                Array.AsReadOnly(q.Clues.Select(c => new TeammateClue(c.Player, c.Club)).ToArray()))).ToArray(),
            document.Players);
    }

    internal static QuestionBank FromSamples() => new(QuestionBanks.LegacyId,
        SampleQuestions.All.Select(q => new QuizQuestion(q.Id, q.AnswerPlayerId, q.Clues)).ToArray(),
        SamplePlayers.All.ToArray());

    private sealed record BankDocument(int SchemaVersion, string Id, PlayerOption[] Players, QuestionDocument[] Questions);
    private sealed record QuestionDocument(string Id, int AnswerPlayerId, ClueDocument[] Clues);
    private sealed record ClueDocument(int PlayerId, string Player, int ClubId, string Club, string EvidenceId);
}
