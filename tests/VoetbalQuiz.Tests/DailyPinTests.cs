using Microsoft.EntityFrameworkCore;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>Een lijst vastzetten als daily van een datum (/admin/planning): die gaat boven de weekplanning.</summary>
public sealed class DailyPinTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly QuizDbContext _db;
    private readonly int _winners, _grounds, _review, _snelvuur;

    // Vandaag (TestDb.DefaultNow) is zaterdag 17 oktober 2026.
    private static readonly DateOnly Saturday = new(2026, 10, 17), Sunday = new(2026, 10, 18),
        Monday = new(2026, 10, 19), Tuesday = new(2026, 10, 20);

    public DailyPinTests()
    {
        _db = _t.Db;
        for (var i = 1; i <= 12; i++)
            _db.Players.Add(new Player { Name = $"Speler {i}", Status = PlayerStatus.Approved, Hints = [.. Enumerable.Range(1, 5).Select(h => $"Tip {h}")] });
        _winners = AddList("Winnaars", PlayerStatus.Approved);
        _grounds = AddList("Stadions", PlayerStatus.Approved);
        _review = AddList("Nog na te kijken", PlayerStatus.Review);
        var snel = new QuizItem { Type = QuestionType.Snelvuur, Key = "snel", Data = "{}", Status = PlayerStatus.Approved };
        _db.QuizItems.Add(snel);
        _db.SaveChanges();
        _snelvuur = snel.Id;
    }

    public void Dispose() => _t.Dispose();

    private int AddList(string question, PlayerStatus status)
    {
        var data = new LijstData(question, [new("1", "Naam A"), new("2", "Naam B")], [new("Naam A", []), new("Naam B", [])]);
        var item = new QuizItem { Type = QuestionType.Lijst, Key = question, Data = QuestionEngine.Serialize(data), Status = status };
        _db.QuizItems.Add(item);
        _db.SaveChanges();
        return item.Id;
    }

    private Task PinAsync(DateOnly date, int item) => _t.Admin.PinAsync(new DailyPinRequest(date, item), "sander");

    [Fact]
    public async Task A_pinned_list_is_the_daily_of_that_day_whatever_the_schedule()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.WieBenIk)]);
        await PinAsync(Saturday, _grounds);

        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(Saturday);

        var q = Assert.Single(challenge.Questions);
        Assert.Equal((QuestionType.Lijst, _grounds), (q.Type, q.QuizItemId!.Value));
    }

    [Fact]
    public async Task A_list_pinned_later_is_kept_out_of_an_automatic_list_day()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Monday, QuestionType.Lijst)]);
        await PinAsync(Tuesday, _winners);

        var monday = await _t.Quiz.GetOrCreateChallengeAsync(Monday);
        var tuesday = await _t.Quiz.GetOrCreateChallengeAsync(Tuesday);

        Assert.Equal(_grounds, Assert.Single(monday.Questions).QuizItemId);
        Assert.Equal(_winners, Assert.Single(tuesday.Questions).QuizItemId);
    }

    [Fact]
    public async Task Pinning_again_on_the_same_day_replaces_it_and_a_list_is_pinned_on_one_day_only()
    {
        await PinAsync(Monday, _winners);
        await PinAsync(Monday, _grounds);
        Assert.Equal(_grounds, Assert.Single(await _db.DailyPins.ToListAsync()).QuizItemId);

        var ex = await Assert.ThrowsAsync<QuizException>(() => PinAsync(Tuesday, _grounds));
        Assert.Contains("19/10/2026", ex.Message);
    }

    [Fact]
    public async Task Only_an_approved_list_on_a_coming_day_that_has_not_started_and_is_not_sunday()
    {
        await Assert.ThrowsAsync<QuizException>(() => PinAsync(Monday, _review));
        await Assert.ThrowsAsync<QuizException>(() => PinAsync(Monday, _snelvuur));
        await Assert.ThrowsAsync<QuizException>(() => PinAsync(Sunday, _winners));
        await Assert.ThrowsAsync<QuizException>(() => PinAsync(Saturday.AddDays(-1), _winners));

        await _t.Quiz.GetOrCreateChallengeAsync(Saturday);
        await Assert.ThrowsAsync<QuizException>(() => PinAsync(Saturday, _winners));
        Assert.Empty(await _db.DailyPins.ToListAsync());
    }

    [Fact]
    public async Task Unpinning_gives_the_day_back_to_the_schedule_until_it_has_started()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.WieBenIk)]);
        await PinAsync(Saturday, _winners);
        await PinAsync(Monday, _grounds);
        await _t.Admin.UnpinAsync(Saturday);

        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(Saturday);
        Assert.All(challenge.Questions, q => Assert.Equal(QuestionType.WieBenIk, q.Type));

        await _t.Quiz.GetOrCreateChallengeAsync(Monday);
        await Assert.ThrowsAsync<QuizException>(() => _t.Admin.UnpinAsync(Monday));
        var pin = Assert.Single(await _t.Admin.PinsAsync());
        Assert.True(pin.Started);
    }

    [Fact]
    public async Task A_list_rejected_after_pinning_does_not_play_and_the_schedule_takes_over()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.WieBenIk)]);
        await PinAsync(Saturday, _winners);
        var item = await _db.QuizItems.FindAsync(_winners);
        item!.Status = PlayerStatus.Rejected;
        await _db.SaveChangesAsync();

        Assert.NotNull(Assert.Single(await _t.Admin.PinsAsync()).Problem);
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(Saturday);
        Assert.All(challenge.Questions, q => Assert.Equal(QuestionType.WieBenIk, q.Type));
    }

    [Fact]
    public async Task The_list_shows_where_it_is_pinned_and_when_it_last_played()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.WieBenIk)]);
        await PinAsync(Saturday, _winners);
        await _t.Quiz.GetOrCreateChallengeAsync(Saturday);
        await PinAsync(Tuesday, _grounds);

        var winners = await _t.Admin.QuizItemAsync(_winners);
        var grounds = await _t.Admin.QuizItemAsync(_grounds);

        Assert.Equal((Saturday, (DateOnly?)null), (winners.PinnedOn!.Single(), grounds.LastUsed));
        Assert.Equal(Saturday, winners.LastUsed);
        Assert.Equal([Tuesday], grounds.PinnedOn!);
    }

    [Fact]
    public void A_short_list_gets_the_short_clock()
    {
        Assert.Equal(QuestionRules.LijstShortSeconds, QuestionRules.LijstSecondsFor(10));
        Assert.Equal(QuestionRules.LijstShortSeconds, QuestionRules.LijstSecondsFor(QuestionRules.LijstShortNames));
        Assert.Equal(QuestionRules.LijstSeconds, QuestionRules.LijstSecondsFor(QuestionRules.LijstShortNames + 1));
    }
}
