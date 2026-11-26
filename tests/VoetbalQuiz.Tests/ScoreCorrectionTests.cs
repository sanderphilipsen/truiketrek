using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>VAR-correcties: punten achteraf op de daily van een dag (zie <see cref="ScoreCorrectionRules"/>).</summary>
public sealed class ScoreCorrectionTests : IDisposable
{
    private readonly TestDb _t = new();

    public ScoreCorrectionTests()
    {
        for (var i = 1; i <= 30; i++)
        {
            _t.Db.Players.Add(new Player
            {
                Name = $"Speler {i}", Status = PlayerStatus.Approved,
                Hints = [.. Enumerable.Range(1, 5).Select(h => $"Tip {h}")], Sources = ["https://example.org"],
            });
        }
        _t.Db.SaveChanges();
    }

    public void Dispose() => _t.Dispose();

    private DateOnly Today => _t.Quiz.Today;

    /// <summary>De daily van vandaag helemaal spelen: de eerste <paramref name="correct"/> vragen juist bij de eerste tip, de rest passen.</summary>
    private async Task PlayAsync(string userId, int correct)
    {
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(Today);
        foreach (var q in challenge.Questions.OrderBy(q => q.Number))
        {
            await _t.Quiz.StartAsync(userId, q.Number);
            if (q.Number <= correct) await _t.Quiz.GuessAsync(userId, q.Number, q.Player!.Name);
            else await _t.Quiz.GiveUpAsync(userId, q.Number);
        }
    }

    private Task<AdminScoreCorrection> GrantAsync(string userName, int points, DateOnly? date = null, string? reason = null) =>
        _t.Corrections.GrantAsync(new ScoreCorrectionRequest(userName, date ?? Today, points, reason), "admin");

    [Fact]
    public async Task Correction_counts_in_day_score_leaderboard_month_and_xp()
    {
        var jan = _t.AddUser("jan");
        await PlayAsync(jan, correct: 3); // 300
        var xpBefore = (await _t.Results.XpInputsAsync())[jan];

        var granted = await GrantAsync("jan", 75, reason: "Vraag 4: de foto laadde niet");

        Assert.Equal(75, granted.Points);
        Assert.Equal(375, (await _t.Quiz.GetOverviewAsync(jan)).TotalPoints);
        Assert.Equal(375, (await _t.Results.GetDailyLeaderboardAsync(jan)).Entries.Single().Points);
        var month = (await _t.Ranking.GetAsync(jan, Today.Year, Today.Month)).Entries.Single();
        Assert.Equal(375, month.Daily);

        var xpAfter = (await _t.Results.XpInputsAsync())[jan];
        Assert.Equal(xpBefore.CorrectPoints + 75, xpAfter.CorrectPoints);
        // Een correctie is geen gespeelde vraag.
        Assert.Equal(xpBefore.QuestionsPlayed, xpAfter.QuestionsPlayed);
        Assert.Equal(xpBefore.DaysCompleted, xpAfter.DaysCompleted);
    }

    [Fact]
    public async Task Correction_is_capped_at_the_day_maximum()
    {
        var jan = _t.AddUser("jan");
        await PlayAsync(jan, correct: 10); // 1000: al het maximum
        var ex = await Assert.ThrowsAsync<QuizException>(() => GrantAsync("jan", 75));
        Assert.Contains("maximum", ex.Message);

        Assert.Equal(20, ScoreCorrectionRules.Granted(75, 980));
        Assert.Equal(75, ScoreCorrectionRules.Granted(75, 300));
    }

    [Fact]
    public async Task Correction_without_playing_still_counts()
    {
        var jan = _t.AddUser("jan");
        await _t.Quiz.GetOrCreateChallengeAsync(Today);

        await GrantAsync("jan", 75);

        Assert.Equal(75, (await _t.Results.GetDailyLeaderboardAsync(jan)).Entries.Single().Points);
        Assert.Equal(75, (await _t.Ranking.GetAsync(jan, Today.Year, Today.Month)).Entries.Single().Daily);
    }

    [Fact]
    public async Task Correction_before_the_day_ends_can_decide_the_winner()
    {
        var a = _t.AddUser("a");
        var b = _t.AddUser("b");
        await PlayAsync(a, correct: 1); // 100
        await PlayAsync(b, correct: 0); // 0
        await GrantAsync("b", 200);     // nog dezelfde dag: telt volledig mee

        _t.Clock.Advance(TimeSpan.FromDays(1));
        await _t.Results.SettleFinishedDaysAsync();

        var day = _t.Db.DailyChallenges.Single(c => c.SpecialEventId == null);
        Assert.Equal(b, day.WinnerUserId);
        Assert.Equal(200, day.WinnerPoints);
    }

    [Fact]
    public async Task Correction_after_the_day_was_settled_keeps_winner_and_podium()
    {
        var a = _t.AddUser("a");
        var b = _t.AddUser("b");
        await PlayAsync(a, correct: 1); // 100
        await PlayAsync(b, correct: 0); // 0
        var yesterday = Today;

        _t.Clock.Advance(TimeSpan.FromDays(1));
        if (yesterday.Month != Today.Month) return; // de testdatum ligt midden in een maand
        await _t.Results.SettleFinishedDaysAsync();
        await GrantAsync("b", 200, yesterday);

        var day = _t.Db.DailyChallenges.Single(c => c.SpecialEventId == null && c.Date == yesterday);
        Assert.Equal(a, day.WinnerUserId);

        var month = (await _t.Ranking.GetAsync(a, Today.Year, Today.Month)).Entries.ToDictionary(e => e.UserName);
        Assert.Equal(MonthRules.Bonus(1), month["a"].Bonus); // a houdt zijn podiumbonus
        Assert.Equal(0, month["b"].Bonus);                   // b schuift niet achteraf het podium op
        Assert.Equal(200, month["b"].Daily);                 // maar de punten zelf tellen wel
    }

    [Fact]
    public async Task Only_days_of_the_current_month_up_to_today()
    {
        _t.AddUser("jan");
        await _t.Quiz.GetOrCreateChallengeAsync(Today);

        await Assert.ThrowsAsync<QuizException>(() => GrantAsync("jan", 75, Today.AddDays(1)));
        await Assert.ThrowsAsync<QuizException>(() => GrantAsync("jan", 75, new DateOnly(Today.Year, Today.Month, 1).AddDays(-1)));
        await Assert.ThrowsAsync<QuizException>(() => GrantAsync("niemand", 75));
        await Assert.ThrowsAsync<QuizException>(() => GrantAsync("jan", 0));
        // Geen daily op die dag.
        await Assert.ThrowsAsync<QuizException>(() => GrantAsync("jan", 75, new DateOnly(Today.Year, Today.Month, 1)));
    }

    [Fact]
    public async Task Popup_shows_once_and_only_to_its_player()
    {
        var jan = _t.AddUser("jan");
        var piet = _t.AddUser("piet");
        await PlayAsync(jan, correct: 2); // 200
        var granted = await GrantAsync("jan", 75, reason: "Vraag 4: de foto laadde niet");

        var review = await _t.Corrections.PendingAsync(jan);
        var decision = Assert.Single(review.Decisions);
        Assert.Equal((75, 275, "Vraag 4: de foto laadde niet"), (decision.Points, decision.DayPoints, decision.Reason));
        Assert.Empty((await _t.Corrections.PendingAsync(piet)).Decisions);

        // Een ander kan de popup van jan niet wegklikken.
        await _t.Corrections.MarkSeenAsync(piet, [granted.Id]);
        Assert.Single((await _t.Corrections.PendingAsync(jan)).Decisions);

        await _t.Corrections.MarkSeenAsync(jan, [granted.Id]);
        Assert.Empty((await _t.Corrections.PendingAsync(jan)).Decisions);
        // Gezien: intrekken kan niet meer, de punten blijven.
        await Assert.ThrowsAsync<QuizException>(() => _t.Corrections.RevokeAsync(granted.Id));
        Assert.Equal(275, (await _t.Quiz.GetOverviewAsync(jan)).TotalPoints);
    }

    [Fact]
    public async Task Unseen_correction_can_be_revoked()
    {
        var jan = _t.AddUser("jan");
        await PlayAsync(jan, correct: 2);
        var granted = await GrantAsync("jan", 75);

        await _t.Corrections.RevokeAsync(granted.Id);

        Assert.Equal(200, (await _t.Quiz.GetOverviewAsync(jan)).TotalPoints);
        Assert.Empty((await _t.Corrections.PendingAsync(jan)).Decisions);
        Assert.Empty((await _t.Corrections.ListAsync("jan"))!);
    }
}
