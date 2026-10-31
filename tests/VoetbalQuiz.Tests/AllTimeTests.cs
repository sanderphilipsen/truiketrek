using Microsoft.EntityFrameworkCore;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>All-time: gemiddelde per vraag × een bonus voor volume, met daily, specials en online (backlog 044).</summary>
public sealed class AllTimeTests : IDisposable
{
    /// <summary>Dinsdag 10 november 2026, 12:00 in België: all-time is open.</summary>
    private static readonly DateTimeOffset November10 = new(2026, 11, 10, 11, 0, 0, TimeSpan.Zero);

    private static readonly DateOnly Today = new(2026, 11, 10);

    private readonly TestDb _t;
    private readonly QuizDbContext _db;
    private readonly AllTimeService _allTime;

    public AllTimeTests() : this(November10) { }

    private AllTimeTests(DateTimeOffset now)
    {
        _t = new TestDb(now);
        _db = _t.Db;
        _allTime = _t.AllTime;
    }

    private string User(string name) => _t.AddUser(name);

    /// <summary>
    /// Een daily op <paramref name="date"/> (10 vragen "Wie ben ik?", 100 punten waard): de speler beantwoordt er
    /// <paramref name="answered"/> met <paramref name="points"/> punten elk en raakt de rest niet aan.
    /// </summary>
    private void Daily(DateOnly date, string userId, int points, int answered = GameRules.QuestionsPerDay)
    {
        var challenge = _db.DailyChallenges.Include(c => c.Questions).SingleOrDefault(c => c.Date == date && c.SpecialEventId == null);
        if (challenge is null)
        {
            challenge = new DailyChallenge
            {
                Date = date,
                Questions = [.. Enumerable.Range(1, GameRules.QuestionsPerDay).Select(n => new DailyQuestion { Number = n })],
            };
            _db.DailyChallenges.Add(challenge);
            _db.SaveChanges();
        }
        var start = QuizDay.StartOfDayUtc(date).AddHours(9);
        foreach (var q in challenge.Questions.OrderBy(q => q.Number).Take(answered))
            _db.Attempts.Add(new Attempt
            {
                UserId = userId, DailyQuestionId = q.Id, StartedAt = start, AnsweredAt = start.AddMinutes(1),
                Points = points, Correct = points > 0,
            });
        _db.SaveChanges();
    }

    /// <summary>Elke dag vanaf <paramref name="from"/> een volle daily met dezelfde score.</summary>
    private void Days(string userId, DateOnly from, int days, int points)
    {
        for (var i = 0; i < days; i++) Daily(from.AddDays(i), userId, points);
    }

    /// <summary>
    /// Een uitgespeelde online wedstrijd op <paramref name="finished"/> met <paramref name="questions"/> vragen;
    /// elke speler haalt op elke vraag de opgegeven basispunten (null = niet beantwoord) en een positiebonus van 50.
    /// </summary>
    private void Match(DateTime finished, int questions, bool derby, params (string UserId, int? Points)[] players) =>
        Match(MatchStatus.Finished, finished, questions, derby, players);

    private void Match(MatchStatus status, DateTime finished, int questions, bool derby, params (string UserId, int? Points)[] players)
    {
        _db.Matches.Add(new Match
        {
            Name = "Partijtje", HostUserId = players[0].UserId, Seats = players.Length, Status = status, Derby = derby,
            CreatedAt = finished.AddMinutes(-10), StartedAt = finished.AddMinutes(-9), FinishedAt = finished,
            Players = [.. players.Select((p, i) => new MatchPlayer { UserId = p.UserId, Rank = i + 1, JoinedAt = finished.AddMinutes(-10) })],
            Questions = [.. Enumerable.Range(1, questions).Select(n => new MatchQuestion
            {
                Number = n, StartsAt = finished.AddMinutes(-9), EndedAt = finished.AddSeconds(-n),
                Answers = [.. players.Where(p => p.Points is not null).Select(p => new MatchAnswer
                {
                    UserId = p.UserId, StartedAt = finished.AddMinutes(-9), AnsweredAt = finished.AddMinutes(-8),
                    Points = p.Points!.Value, Bonus = 50, Correct = true,
                })],
            })],
        });
        _db.SaveChanges();
    }

    private async Task<Dictionary<string, AllTimeEntry>> EntriesAsync(string viewerId) =>
        (await _allTime.GetAsync(viewerId)).Entries.ToDictionary(e => e.UserName);

    // ---------- De formule ----------

    [Theory]
    // Het voorbeeld uit backlog 044, met een gemiddelde van iedereen van 50%.
    [InlineData(900, 0.50, 734)] // veelspeler
    [InlineData(600, 0.60, 826)] // trouwe speler
    [InlineData(200, 0.80, 883)] // sterk, minder vaak
    [InlineData(160, 0.95, 968)] // topper
    [InlineData(70, 0.95, 762)]  // topper, net boven het minimum
    public void Score_is_quality_times_volume(int questions, double average, int expected) =>
        Assert.Equal(expected, MonthRules.AllTimeScore(questions * average, questions, questions, 0.5));

    [Fact]
    public void Volume_starts_at_one_and_adds_twelve_percent_per_doubling()
    {
        Assert.Equal(1, MonthRules.AllTimeVolume(MonthRules.AllTimeMinQuestions));
        Assert.Equal(1, MonthRules.AllTimeVolume(10)); // onder het minimum geen straf: daar sta je nog niet in
        Assert.Equal(1.12, MonthRules.AllTimeVolume(2 * MonthRules.AllTimeMinQuestions), 6);
        Assert.Equal(1.24, MonthRules.AllTimeVolume(4 * MonthRules.AllTimeMinQuestions), 6);
    }

    [Fact]
    public void Few_questions_are_pulled_towards_the_average()
    {
        // 60 vragen aan 100% met een gemiddelde van 50%: kwaliteit 75%, niet 100%.
        Assert.Equal(0.75, MonthRules.AllTimeQuality(60, 60, 0.5), 6);
        // Hoe meer vragen, hoe dichter bij je eigen gemiddelde.
        Assert.True(MonthRules.AllTimeQuality(600, 600, 0.5) > 0.9);
    }

    // ---------- Wie erin staat ----------

    [Fact]
    public async Task All_time_is_closed_before_november_2026()
    {
        using var t = new AllTimeTests(TestDb.DefaultNow); // 17 oktober
        var a = t.User("a");
        t.Days(a, new DateOnly(2026, 10, 1), 10, 100);
        var ranking = await t._allTime.GetAsync(a);
        Assert.Empty(ranking.Entries);
        Assert.Null(ranking.MyQuestions);
    }

    [Fact]
    public async Task You_need_sixty_questions_to_be_ranked()
    {
        var a = User("a"); var b = User("b");
        Days(a, new DateOnly(2026, 10, 1), 6, 100);  // 60 vragen
        Days(b, new DateOnly(2026, 10, 1), 5, 100);  // 50 vragen

        var forA = await _allTime.GetAsync(a);
        Assert.Equal(["a"], forA.Entries.Select(e => e.UserName));
        Assert.Null(forA.MyQuestions);
        Assert.Equal((60, 100), (forA.Entries[0].Questions, forA.Entries[0].Average));

        var forB = await _allTime.GetAsync(b);
        Assert.Equal(50, forB.MyQuestions);
        Assert.DoesNotContain(forB.Entries, e => e.IsMe);
    }

    [Fact]
    public async Task September_does_not_count()
    {
        var a = User("a");
        Days(a, new DateOnly(2026, 9, 20), 10, 100); // 20 t/m 29 september
        Assert.Equal(0, (await _allTime.GetAsync(a)).MyQuestions);
    }

    [Fact]
    public async Task A_strong_player_with_fewer_questions_can_beat_a_volume_player()
    {
        var volume = User("volume"); var strong = User("strong");
        Days(volume, new DateOnly(2026, 10, 1), 30, 50);  // 300 vragen aan 50%
        Days(strong, new DateOnly(2026, 10, 1), 8, 90);   // 80 vragen aan 90%

        var entries = await EntriesAsync(volume);
        Assert.Equal(1, entries["strong"].Rank);
        Assert.Equal(2, entries["volume"].Rank);

        // De score volgt de formule, met het gemiddelde van iedereen: (300 × 0,5 + 80 × 0,9) / 380.
        var average = (300 * 0.5 + 80 * 0.9) / 380;
        Assert.Equal(MonthRules.AllTimeScore(72, 80, 80, average), entries["strong"].Score);
        Assert.Equal(MonthRules.AllTimeScore(150, 300, 300, average), entries["volume"].Score);
    }

    // ---------- Wat telt ----------

    [Fact]
    public async Task Unplayed_questions_of_a_finished_day_count_as_zero_but_today_only_what_you_answered()
    {
        var a = User("a");
        Days(a, new DateOnly(2026, 10, 1), 6, 100);           // 60 vragen aan 100%
        Daily(new DateOnly(2026, 10, 20), a, 100, answered: 1); // begonnen, 9 vragen laten liggen
        Daily(Today, a, 100, answered: 3);                     // vandaag: nog bezig

        var me = (await EntriesAsync(a))["a"];
        Assert.Equal(60 + 10 + 3, me.Questions);
        Assert.Equal((int)Math.Round(100.0 * (60 + 1 + 3) / 73), me.Average);
    }

    [Fact]
    public async Task Online_counts_half_without_position_bonus_and_unanswered_questions_are_zero()
    {
        var a = User("a"); var b = User("b");
        Days(a, new DateOnly(2026, 10, 1), 6, 100); // 60 vragen aan 100%
        Match(QuizDay.StartOfDayUtc(new DateOnly(2026, 11, 2)).AddHours(20), 10, false, (a, 50), (b, null));

        var ranking = await _allTime.GetAsync(b);
        var me = ranking.Entries.Single(e => e.UserName == "a");
        Assert.Equal(70, me.Questions);
        // 10 online vragen aan 50% (de bonus telt niet), elk met gewicht ½: (60 + 10 × ½ × 0,5) / (60 + 10 × ½).
        Assert.Equal((int)Math.Round(100 * 62.5 / 65), me.Average);
        // b beantwoordde niets maar speelde mee: 10 vragen aan 0.
        Assert.Equal(10, ranking.MyQuestions);
    }

    [Fact]
    public async Task Online_counts_at_most_thirty_questions_a_day()
    {
        var a = User("a"); var b = User("b");
        var day = QuizDay.StartOfDayUtc(new DateOnly(2026, 11, 3));
        Match(day.AddHours(18), 20, false, (a, 100), (b, 100));
        Match(day.AddHours(19), 20, false, (a, 100), (b, 100));        // nog 10 tellen
        Match(day.AddDays(1).AddHours(18), 20, false, (a, 100), (b, 100)); // een nieuwe dag
        Days(a, new DateOnly(2026, 10, 1), 1, 100);

        Assert.Equal(MonthRules.AllTimeOnlinePerDay + 20 + 10, (await EntriesAsync(a))["a"].Questions);
    }

    [Fact]
    public async Task Derby_questions_count_for_the_minimum_but_not_for_the_average()
    {
        var a = User("a"); var b = User("b");
        Days(a, new DateOnly(2026, 10, 1), 5, 100); // 50 vragen aan 100%
        Match(QuizDay.StartOfDayUtc(new DateOnly(2026, 11, 2)).AddHours(20), 10, true, (a, 0), (b, 0));

        var me = (await EntriesAsync(a))["a"];
        Assert.Equal((60, 100), (me.Questions, me.Average));
    }

    [Fact]
    public async Task Derby_questions_do_not_add_to_the_volume_bonus()
    {
        var a = User("a"); var b = User("b");
        Days(a, new DateOnly(2026, 10, 1), 6, 100); // 60 vragen aan 100%, het gemiddelde van iedereen is dan 100%
        // Twee dagen een derby van 30 vragen laten liggen: 60 vragen erbij, maar geen volume.
        Match(QuizDay.StartOfDayUtc(new DateOnly(2026, 11, 2)).AddHours(20), 30, true, (a, null), (b, null));
        Match(QuizDay.StartOfDayUtc(new DateOnly(2026, 11, 3)).AddHours(20), 30, true, (a, null), (b, null));

        var me = (await EntriesAsync(a))["a"];
        Assert.Equal(120, me.Questions);
        Assert.Equal(MonthRules.AllTimeScore(60, 60, 60, 1.0), me.Score); // 1000, niet ×1,12
    }

    [Fact]
    public async Task A_match_stopped_because_everyone_left_still_counts()
    {
        var a = User("a"); var b = User("b");
        Days(a, new DateOnly(2026, 10, 1), 6, 100);
        Match(MatchStatus.Cancelled, QuizDay.StartOfDayUtc(new DateOnly(2026, 11, 2)).AddHours(20), 10, false, (a, 0), (b, 0));
        Assert.Equal(70, (await EntriesAsync(a))["a"].Questions);
    }

    [Fact]
    public async Task A_running_special_counts_started_questions_as_zero_until_answered()
    {
        var a = User("a");
        Days(a, new DateOnly(2026, 10, 1), 6, 100);
        var special = new SpecialEvent { Theme = "test", Name = "Test", StartDate = new DateOnly(2026, 11, 8), EndDate = new DateOnly(2026, 11, 15) };
        var challenge = new DailyChallenge
        {
            Date = special.StartDate, SpecialEvent = special,
            Questions = [.. Enumerable.Range(1, GameRules.QuestionsPerDay).Select(n => new DailyQuestion { Number = n })],
        };
        _db.DailyChallenges.Add(challenge);
        _db.SaveChanges();
        var start = QuizDay.StartOfDayUtc(special.StartDate).AddHours(9);
        var (q1, q2) = (challenge.Questions.Single(q => q.Number == 1), challenge.Questions.Single(q => q.Number == 2));
        _db.Attempts.Add(new Attempt { UserId = a, DailyQuestionId = q1.Id, StartedAt = start, AnsweredAt = start.AddMinutes(1), Points = 100, Correct = true });
        _db.Attempts.Add(new Attempt { UserId = a, DailyQuestionId = q2.Id, StartedAt = start.AddMinutes(2) }); // laten openstaan
        _db.SaveChanges();

        var me = (await EntriesAsync(a))["a"];
        Assert.Equal(62, me.Questions); // de 8 niet begonnen vragen tellen pas als de special voorbij is
        Assert.Equal((int)Math.Round(100.0 * 61 / 62), me.Average);
    }

    [Fact]
    public void Prizes_come_from_the_finished_months()
    {
        Assert.False(MonthRules.AllTimeOpen(new DateOnly(2026, 10, 31)));
        Assert.True(MonthRules.AllTimeOpen(new DateOnly(2026, 11, 1)));
        Assert.Empty(MonthRules.AllTimeMonths(new DateOnly(2026, 10, 31)));
        Assert.Equal([(2026, 10)], MonthRules.AllTimeMonths(new DateOnly(2026, 11, 1)));
        Assert.Equal([(2026, 10), (2026, 11), (2026, 12)], MonthRules.AllTimeMonths(new DateOnly(2027, 1, 15)));
    }

    [Fact]
    public async Task A_match_with_one_player_does_not_count()
    {
        var a = User("a");
        Days(a, new DateOnly(2026, 10, 1), 5, 100);
        Match(QuizDay.StartOfDayUtc(new DateOnly(2026, 11, 2)).AddHours(20), 10, false, (a, 100));
        Assert.Equal(50, (await _allTime.GetAsync(a)).MyQuestions);
    }

    // ---------- Pijltjes en prijzen ----------

    [Fact]
    public async Task Movement_compares_with_the_start_of_today()
    {
        var a = User("a"); var b = User("b"); var c = User("c");
        Days(a, new DateOnly(2026, 10, 1), 6, 85);
        Days(b, new DateOnly(2026, 10, 1), 6, 80);
        Days(c, new DateOnly(2026, 10, 1), 5, 0); // 50: nog niet gerangschikt

        // Vandaag: b speelt een perfecte dag en gaat voorbij a; c haalt het minimum (als laatste).
        Daily(Today, b, 100);
        Daily(Today, c, 0);

        var entries = await EntriesAsync(a);
        Assert.Equal((1, 2, 1), (entries["b"].Rank, entries["b"].PreviousRank, entries["b"].Change));
        Assert.Equal(-1, entries["a"].Change);
        Assert.Null(entries["c"].PreviousRank); // nieuw
    }

    [Fact]
    public async Task Trophies_and_golden_balls_still_come_from_the_finished_months()
    {
        var a = User("a"); var b = User("b");
        Days(a, new DateOnly(2026, 10, 1), 6, 100);
        Days(b, new DateOnly(2026, 10, 1), 6, 50);

        var entries = await EntriesAsync(a);
        Assert.Equal((1, 1), (entries["a"].Trophies, entries["a"].GoldenBalls));
        Assert.Equal((1, 0), (entries["b"].Trophies, entries["b"].GoldenBalls));
        Assert.Contains("vragen", MonthRules.AllTimeExplanation);
    }

    // ---------- Dagen op 1 ----------

    [Fact]
    public async Task Days_on_top_are_settled_once_per_finished_day()
    {
        var a = User("a"); var b = User("b");
        Days(a, new DateOnly(2026, 10, 1), 6, 100); // vanaf 6 oktober in de stand, alleen
        Days(b, new DateOnly(2026, 10, 1), 6, 100); // ... samen met b: gedeelde eerste plaats

        // 6 oktober t/m 9 november = 35 dagen gedeeld eerste. Vandaag telt nog niet.
        Assert.Equal(35, await _allTime.DaysTopAsync(a));
        Assert.Equal(35, await _allTime.DaysTopAsync(b));
        Assert.Equal(40, await _db.AllTimeDays.CountAsync()); // 1 oktober t/m 9 november, ook de dagen zonder nummer 1
        await _allTime.GetAsync(a); // nog eens vastleggen: niets dubbel
        Assert.Equal(70, await _db.AllTimeLeaders.CountAsync());

        // b speelt vandaag een slechte dag: morgen telt die dag enkel voor a.
        Daily(Today, b, 0);
        _t.Clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(36, await _allTime.DaysTopAsync(a));
        Assert.Equal(35, await _allTime.DaysTopAsync(b));

        var profile = await _t.Progress.GetProfileAsync(b, "a");
        Assert.Equal(36, profile.DaysTopAllTime);
    }

    public void Dispose() => _t.Dispose();
}
