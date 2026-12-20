using System.Text;
using System.Text.Json;
using DiskiChallenge.Core.Entities;
using DiskiChallenge.Core.Rounds;
using Xunit;

namespace DiskiChallenge.UnitTests;

public sealed class QuestionBankTests
{
    [Fact]
    public void CurrentBankContains100DistinctClubQuestionsAndMatchingCatalogue()
    {
        var bank = QuestionBanks.Current;
        Assert.Equal(100, bank.Questions.Count);
        Assert.Equal(2500, bank.Players.Count);
        Assert.Equal(100, bank.Questions.Select(q => q.AnswerPlayerId).Distinct().Count());
        Assert.All(bank.Questions, q =>
        {
            Assert.True(bank.ContainsPlayer(q.AnswerPlayerId));
            Assert.Equal(4, q.Clues.Count);
            Assert.Equal(4, q.Clues.Select(c => c.Club).Distinct().Count());
        });
        Assert.Equal(100, GameOptions.MaximumRounds);
        Assert.Equal(5, GameOptions.DefaultRounds);
        Assert.True(GameOptions.IsValid(100));
        Assert.False(GameOptions.IsValid(101));
    }

    [Fact]
    public void PreviousReviewedBankRemainsAvailableForSavedGames()
    {
        var bank = QuestionBanks.Get(QuestionBanks.PreviousReviewedId);
        Assert.Equal(87, bank.Questions.Count);
        Assert.Equal(2500, bank.Players.Count);
    }

    [Fact]
    public void AFullGameUsesEveryQuestionOnceAndExhaustionIsExplicit()
    {
        var bank = QuestionBanks.Current;
        var used = new List<string>();
        for (var n = 0; n < bank.Questions.Count; n++)
            used.Add(QuestionSelection.Choose(bank, used, used).Id);
        Assert.Equal(100, used.Distinct().Count());
        Assert.Throws<InvalidOperationException>(() => QuestionSelection.Choose(bank, used, used));
    }

    [Fact]
    public void ReplayPrefersUnseenQuestionsAndStillWorksAfterRoomPoolExhaustion()
    {
        var bank = QuestionBanks.Current;
        var unseen = bank.Questions.Last();
        var seen = bank.Questions.SkipLast(1).Select(q => q.Id).ToArray();
        Assert.Equal(unseen.Id, QuestionSelection.Choose(bank, [], seen).Id);
        var used = bank.Questions.SkipLast(1).Select(q => q.Id).ToArray();
        Assert.Equal(unseen.Id, QuestionSelection.Choose(bank, used, bank.Questions.Select(q => q.Id).ToArray()).Id);
    }

    [Fact]
    public void SavedSampleRoundsKeepTheirAnswerAndSeparatePlayerIds()
    {
        var start = DateTimeOffset.UtcNow;
        var old = new GameRound(Guid.NewGuid(), Guid.NewGuid(), 1, "sample-messi-v1", start, start.AddSeconds(35));
        var active = RoundViewFactory.Create(old, start);
        Assert.Equal(QuestionBanks.LegacyId, active.PlayerCatalogId);
        Assert.Null(active.Round.Answer);
        Assert.Equal("Lionel Messi", RoundViewFactory.Create(old, old.EndsAt).Round.Answer);
        Assert.Equal(20, QuestionBanks.Legacy.Players.Count);
        Assert.True(QuestionBanks.Legacy.ContainsPlayer(1));
        Assert.False(QuestionBanks.Legacy.ContainsPlayer(342229));
        Assert.False(QuestionBanks.Current.ContainsPlayer(1));
    }

    [Fact]
    public void PublicRoundOnlyRevealsNameAtDeadlineAndNeverSerializesAnswerIdsOrEvidence()
    {
        var bank = QuestionBanks.Current;
        var q = bank.Questions.First();
        var start = DateTimeOffset.UtcNow;
        var round = new GameRound(Guid.NewGuid(), Guid.NewGuid(), 1, q.Id, start, start.AddSeconds(35))
        { QuestionBankId = bank.Id, TotalRounds = 1 };
        var active = RoundViewFactory.Create(round, start);
        var json = JsonSerializer.Serialize(active, JsonSerializerOptions.Web);
        Assert.Null(active.Round.Answer);
        Assert.DoesNotContain("answerPlayerId", json);
        Assert.DoesNotContain("evidence", json);
        Assert.DoesNotContain(q.Id, json);
        Assert.DoesNotContain("review", json.Replace(bank.Id, ""));
        Assert.Equal(bank.AnswerFor(q), RoundViewFactory.Create(round, round.EndsAt).Round.Answer);
    }

    [Fact]
    public void DuplicateCatalogueNamesHaveDistinctVisibleLabels()
    {
        var groups = QuestionBanks.Current.Players.GroupBy(p => p.Name).Where(g => g.Count() > 1).ToArray();
        Assert.NotEmpty(groups);
        Assert.All(groups, group => Assert.Equal(group.Count(), group.Select(p => p.DisplayLabel).Distinct().Count()));
    }

    [Theory]
    [InlineData("answer")]
    [InlineData("clue")]
    [InlineData("duplicate")]
    [InlineData("version")]
    public void InvalidBankFailsBeforeItCanBeUsed(string fault)
    {
        var players = Enumerable.Range(1, 5).Select(n => new { id = n, name = "Player " + n, displayName = "Player " + n }).ToArray();
        var clues = Enumerable.Range(2, 4).Select(n => new
        {
            playerId = fault == "clue" ? 1 : n, player = "Player " + n, clubId = 10, club = "Club", evidenceId = "pair-1-" + n
        }).ToArray();
        var payload = JsonSerializer.Serialize(new
        {
            schemaVersion = fault == "version" ? 2 : 1, id = "test-v1",
            players = fault == "duplicate" ? players.Append(players[0]).ToArray() : players,
            questions = new[] { new { id = "q1", answerPlayerId = fault == "answer" ? 99 : 1, clues } }
        });
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        Assert.Throws<InvalidDataException>(() => QuestionBank.Load(stream, "test-v1"));
    }
}
