using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>De Makelaar: deals, de scout, de commissie en de echte rondes in makelaar.json tegen de spelersfiches.</summary>
public sealed class MakelaarTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly QuizDbContext _db;
    private readonly string _me;

    public MakelaarTests()
    {
        _db = _t.Db;
        for (var i = 1; i <= 15; i++)
            _db.Players.Add(new Player { Name = $"Speler {i}", Status = PlayerStatus.Approved, Hints = [.. Enumerable.Range(1, 5).Select(h => $"Tip {h}")] });
        for (var i = 0; i < 5; i++) // meer rondes dan een dag nodig heeft (QuestionRules.MakelaarPerDay)
            _db.QuizItems.Add(new QuizItem { Type = QuestionType.Makelaar, Key = $"Ronde {i}", Data = QuestionEngine.Serialize(Round($"Ronde {i}")), Status = PlayerStatus.Approved });
        var user = new AppUser { UserName = "makelaar" };
        _db.Users.Add(user);
        _db.SaveChanges();
        _me = user.Id;
    }

    /// <summary>Portefeuille A..H; telefoontje n zoekt de n-de speler (A..E), met de lokker F, G of H.</summary>
    private static MakelaarData Round(string title) => new(title,
        [.. "ABCDEFGH".Select(c => $"Makelaar {c}")],
        [.. "ABCDE".Select((c, i) => new MakelaarCall($"Club {c}", [new($"Eis {c}1"), new($"Eis {c}2", "positie", "Spits")],
            $"Makelaar {c}", $"Makelaar {"FGH"[i % 3]}", $"Uitleg {c}"))]);

    private async Task<QuestionState> StartAsync()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Makelaar)]); // 17/10/2026 is een zaterdag
        return await _t.Quiz.StartAsync(_me, 1);
    }

    /// <summary>De getoonde kaart van een speler (de server schudt de portefeuille).</summary>
    private static int Card(QuestionState s, string name) => s.View!.Makelaar!.Portfolio.FindIndex(k => k.Name == name);

    private Task<QuestionState> SellAsync(QuestionState s, string name) =>
        _t.Quiz.GuessAsync(_me, 1, QuestionRules.MakelaarGuess(s.View!.Makelaar!.Call, Card(s, name)));

    [Fact]
    public void Three_rounds_fill_a_day() =>
        Assert.Equal(new Dictionary<QuestionType, int> { [QuestionType.Makelaar] = 3 }, QuestionTypes.Mix([QuestionType.Makelaar]));

    [Theory]
    [InlineData(5, true, 90, false, 333)] // alles juist, bliksemsnel
    [InlineData(5, true, 60, false, 322)] // twee derde van de klok over: 22 commissie
    [InlineData(3, true, 90, false, 200)] // 3 × 60 + 33 × 3/5
    [InlineData(3, false, 90, false, 180)] // niet alles afgehandeld: geen commissie
    [InlineData(5, true, 0, true, 260)]   // scout kost 40
    [InlineData(0, false, 0, true, 0)]    // nooit onder 0
    public void Points_are_deals_plus_commission_minus_the_scout(int right, bool all, double left, bool scout, int points) =>
        Assert.Equal(points, QuestionRules.MakelaarPoints(right, all, left, scout));

    [Fact]
    public async Task Only_the_current_call_is_shown_and_the_portfolio_is_shuffled()
    {
        var start = await StartAsync();
        var m = start.View!.Makelaar!;
        Assert.Equal("Club A", m.Club);
        Assert.Equal(["Eis A1", "Eis A2"], m.Eisen);
        Assert.Equal((1, 5), (m.Call, m.Calls));
        Assert.Equal(QuestionRules.MakelaarPortfolio, m.Portfolio.Count);
        Assert.NotEqual(Round("x").Portfolio, m.Portfolio.Select(k => k.Name));

        var json = JsonSerializer.Serialize(start);
        Assert.DoesNotContain("Club B", json);
        Assert.DoesNotContain("Uitleg", json);

        // Herladen toont dezelfde volgorde.
        Assert.Equal(m.Portfolio, (await _t.Quiz.GetStateAsync(_me, 1)).View!.Makelaar!.Portfolio);
    }

    [Fact]
    public void In_a_mix_a_round_counts_as_three_questions() =>
        Assert.Equal(new Dictionary<QuestionType, int> { [QuestionType.WieBenIk] = 3, [QuestionType.Makelaar] = 2 },
            QuestionTypes.Mix([QuestionType.WieBenIk, QuestionType.Makelaar]));

    [Fact]
    public async Task Halfway_the_view_shows_no_later_call_and_no_explanation()
    {
        var s = await StartAsync();
        s = await SellAsync(s, "Makelaar A");
        s = await SellAsync(s, "Makelaar C"); // fout: Club B zocht B
        s = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.MakelaarScout);

        var json = JsonSerializer.Serialize(s, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        foreach (var later in new[] { "Club D", "Eis D1", "Eis E1", "Uitleg" })
            Assert.DoesNotContain(later, json);
        var deals = s.View!.Makelaar!.Deals;
        Assert.Null(deals[0].Answer);
        Assert.Equal("Makelaar B", deals[1].Answer);
    }

    [Fact]
    public async Task A_round_does_not_share_players_with_a_fiche_in_the_same_daily()
    {
        // Vier fiches over Makelaar A..D; drie rondes met een eigen portefeuille, twee met Makelaar A..H; de mix vraagt er twee.
        foreach (var (item, i) in _db.QuizItems.Where(i => i.Type == QuestionType.Makelaar).OrderBy(i => i.Id).ToList().Select((x, i) => (x, i)))
            if (i < 3) item.Data = QuestionEngine.Serialize(Round(item.Key) with
            {
                Portfolio = [.. "ABCDEFGH".Select(c => $"Schoon{i} {c}")],
                Calls = [.. Round(item.Key).Calls.Select(c => c with { Answer = c.Answer.Replace("Makelaar", $"Schoon{i}"), Decoy = c.Decoy!.Replace("Makelaar", $"Schoon{i}") })],
            });
        foreach (var c in "ABCD")
            _db.QuizItems.Add(new QuizItem { Type = QuestionType.Fiche, Key = $"Makelaar {c}", Status = PlayerStatus.Approved,
                Data = QuestionEngine.Serialize(new FicheData($"Makelaar {c}", [], 180, 1990, "Spits", 10, 1, "België", "Club")) });
        await _db.SaveChangesAsync();
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Fiche, [QuestionType.Fiche, QuestionType.Makelaar])]);

        var rounds = (await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today)).Questions.Where(q => q.Type == QuestionType.Makelaar).ToList();
        Assert.Equal(2, rounds.Count);
        Assert.All(rounds, q => Assert.StartsWith("Schoon", QuestionEngine.Parse<MakelaarData>(q.QuizItem!.Data).Portfolio[0]));
    }

    [Fact]
    public async Task Five_right_deals_score_all_points_with_commission()
    {
        var s = await StartAsync();
        foreach (var c in "ABCD")
        {
            s = await SellAsync(s, $"Makelaar {c}");
            Assert.True(s.View!.Makelaar!.Deals[^1].Right);
        }
        Assert.Equal(4 * QuestionRules.MakelaarDealPoints, s.View!.Makelaar!.PointsNow);

        _t.Clock.Advance(TimeSpan.FromSeconds(GameRules.LatencyGraceSeconds + 60));
        var done = await SellAsync(s, "Makelaar E");
        Assert.True(done.Result!.Correct);
        Assert.Equal(311, done.Result.Points); // 5 × 60 + een derde van 33 commissie
        Assert.All(done.Result.AllHints, h => Assert.StartsWith("✅", h));
        Assert.Contains("Uitleg A", done.Result.AllHints[0]);
    }

    [Fact]
    public async Task A_wrong_deal_costs_the_card_and_the_call_and_can_ruin_a_later_call()
    {
        var s = await StartAsync();
        s = await SellAsync(s, "Makelaar B"); // Club A wou A; B is nu weg, terwijl Club B hem zoekt
        var deal = s.View!.Makelaar!.Deals.Single();
        Assert.False(deal.Right);
        Assert.Equal(("Makelaar B", "Makelaar A"), (deal.Sold, deal.Answer));
        Assert.Equal("Club B", s.View.Makelaar.Club);
        Assert.True(s.View.Makelaar.Portfolio[Card(s, "Makelaar B")].Sold);
        Assert.False(s.View.Makelaar.Portfolio[Card(s, "Makelaar A")].Sold);

        // Een verkochte speler kan je niet nog eens verkopen: geen poging, niets wijzigt.
        var again = await SellAsync(s, "Makelaar B");
        Assert.Single(again.View!.Makelaar!.Deals);

        foreach (var c in "ACDE") s = await SellAsync(s, $"Makelaar {c}");
        Assert.False(s.Result!.Correct);
        Assert.Equal(200, s.Result.Points); // 3 deals × 60 + 33 × 3/5 commissie
        Assert.Equal(["❌", "❌", "✅", "✅", "✅"], s.Result.AllHints.Select(h => h[..1]));
    }

    [Fact]
    public async Task A_deal_for_another_call_is_ignored()
    {
        var s = await StartAsync();
        var stale = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.MakelaarGuess(2, Card(s, "Makelaar B")));
        Assert.Empty(stale.View!.Makelaar!.Deals);
        foreach (var bad in new[] { "1:99", "1:-1", "x", "" })
            Assert.Empty((await _t.Quiz.GuessAsync(_me, 1, bad)).View!.Makelaar!.Deals);
    }

    [Fact]
    public async Task The_scout_removes_the_decoy_once_and_never_an_answer()
    {
        var s = await StartAsync();
        Assert.True(s.View!.Makelaar!.ScoutAvailable);
        s = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.MakelaarScout);
        var m = s.View!.Makelaar!;
        Assert.Equal("Makelaar F", m.Portfolio.Single(k => k.Scouted).Name);
        Assert.False(m.ScoutAvailable);
        Assert.Equal(0, m.PointsNow);

        // Een weggevallen speler kan je niet verkopen; een tweede scout doet niets.
        Assert.Empty((await SellAsync(s, "Makelaar F")).View!.Makelaar!.Deals);
        Assert.Single((await _t.Quiz.GuessAsync(_me, 1, QuestionRules.MakelaarScout)).View!.Makelaar!.Portfolio, k => k.Scouted);

        foreach (var c in "ABCDE") s = await SellAsync(s, $"Makelaar {c}");
        Assert.Equal(QuestionTypes.Get(QuestionType.Makelaar).MaxPoints - QuestionRules.MakelaarScoutCost, s.Result!.Points);
        Assert.Contains("scout", s.Result.Explanation);
    }

    [Fact]
    public async Task The_scout_never_removes_a_decoy_that_a_later_call_needs()
    {
        // De lokker van het eerste telefoontje is het antwoord van het tweede: de scout kiest dan iemand die nergens past.
        foreach (var item in _db.QuizItems.Where(i => i.Type == QuestionType.Makelaar))
        {
            var data = QuestionEngine.Parse<MakelaarData>(item.Data);
            item.Data = QuestionEngine.Serialize(data with { Calls = [.. data.Calls.Select((c, i) => i == 0 ? c with { Decoy = "Makelaar B" } : c)] });
        }
        await _db.SaveChangesAsync();

        await StartAsync();
        var s = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.MakelaarScout);
        var scouted = s.View!.Makelaar!.Portfolio.Single(k => k.Scouted).Name;
        Assert.Contains(scouted, new[] { "Makelaar F", "Makelaar G", "Makelaar H" });
    }

    [Fact]
    public async Task The_scout_is_gone_after_the_last_call()
    {
        var s = await StartAsync();
        foreach (var c in "ABCDE") s = await SellAsync(s, $"Makelaar {c}");
        Assert.False(s.View!.Makelaar!.ScoutAvailable);
        Assert.DoesNotContain("scout", s.Result!.Explanation);
    }

    [Fact]
    public async Task Stopping_early_keeps_the_deals_without_commission()
    {
        var s = await StartAsync();
        s = await SellAsync(s, "Makelaar A");
        s = await SellAsync(s, "Makelaar B");
        var stopped = await _t.Quiz.GiveUpAsync(_me, 1);
        Assert.Equal(2 * QuestionRules.MakelaarDealPoints, stopped.Result!.Points);
        Assert.Equal("⌛", stopped.Result.AllHints[^1][..1]);
    }

    [Fact]
    public async Task Time_out_keeps_the_deals_without_commission()
    {
        var s = await StartAsync();
        await SellAsync(s, "Makelaar A");
        _t.Clock.Advance(TimeSpan.FromSeconds(QuestionRules.MakelaarSeconds + GameRules.LatencyGraceSeconds + 1));
        var late = await _t.Quiz.GetStateAsync(_me, 1);
        Assert.True(late.Result!.TimedOut);
        Assert.Equal(QuestionRules.MakelaarDealPoints, late.Result.Points);
    }

    [Fact]
    public void Problems_catch_a_broken_round()
    {
        Assert.Empty(QuestionEngine.Problems(QuestionType.Makelaar, QuestionEngine.Serialize(Round("Goed"))));
        void Broken(Func<MakelaarData, MakelaarData> breakIt, string why) =>
            Assert.True(QuestionEngine.Problems(QuestionType.Makelaar, QuestionEngine.Serialize(breakIt(Round("Fout")))).Count > 0, why);

        Broken(d => d with { Portfolio = d.Portfolio.Take(7).ToList() }, "7 spelers");
        Broken(d => d with { Calls = d.Calls.Take(4).ToList() }, "4 telefoontjes");
        Broken(d => d with { Calls = [.. d.Calls.Select((c, i) => i == 1 ? c with { Answer = "Makelaar A" } : c)] }, "dubbel antwoord");
        Broken(d => d with { Calls = [.. d.Calls.Select((c, i) => i == 0 ? c with { Answer = "Niemand" } : c)] }, "antwoord niet in de portefeuille");
        Broken(d => d with { Calls = [.. d.Calls.Select((c, i) => i == 0 ? c with { Decoy = "Makelaar A" } : c)] }, "lokker is het antwoord zelf");
        Broken(d => d with { Calls = [.. d.Calls.Select((c, i) => i == 0 ? c with { Decoy = "Niemand" } : c)] }, "lokker niet in de portefeuille");
        Broken(d => d with { Calls = [.. d.Calls.Select((c, i) => i == 0 ? c with { Eisen = [new("Vrij 1"), new("Vrij 2")] } : c)] }, "twee vrije eisen");
        Broken(d => d with { Calls = [.. d.Calls.Select((c, i) => i == 0 ? c with { Eisen = [new("Eén", "schoenmaat", "44"), new("Twee")] } : c)] }, "onbekend veld");
    }

    [Fact]
    public async Task A_played_round_keeps_its_portfolio_and_answers()
    {
        await StartAsync();
        var item = await _db.QuizItems.FirstAsync(i => i.Id == _db.DailyQuestions.First(q => q.Number == 1).QuizItemId);
        var data = QuestionEngine.Parse<MakelaarData>(item.Data);
        QuizItemEdit Edit(MakelaarData d) => new(item.Id, QuestionType.Makelaar, QuestionEngine.Serialize(d), item.Difficulty, ["https://example.com"], [],
            PlayerStatus.Approved, null, null, null, 1);

        await Assert.ThrowsAsync<QuizException>(() => _t.Admin.SaveQuizItemAsync(
            Edit(data with { Portfolio = [.. data.Portfolio.Skip(1), data.Portfolio[0]] }), "admin"));
        // Een eis herschrijven mag wel.
        await _t.Admin.SaveQuizItemAsync(Edit(data with { Calls = [.. data.Calls.Select(c => c with { Club = c.Club + " FC" })] }), "admin");
    }

    /// <summary>
    /// De echte rondes: elk antwoord voldoet aan alle eisen met een veld (volgens fiche.json), bij een telefoontje zonder
    /// vrije eis past niemand anders uit de portefeuille, en de lokker valt op minstens één eis af.
    /// </summary>
    [Fact]
    public async Task Every_round_in_the_bank_has_exactly_one_fit_per_call()
    {
        await new QuestionSeeder(_db, ServerContent.Environment(), NullLogger<QuestionSeeder>.Instance).SeedAsync();
        var fiches = (await _db.QuizItems.Where(i => i.Type == QuestionType.Fiche).ToListAsync())
            .Select(i => QuestionEngine.Parse<FicheData>(i.Data)).ToDictionary(f => f.Answer, StringComparer.OrdinalIgnoreCase);
        var rounds = await _db.QuizItems.Where(i => i.Type == QuestionType.Makelaar && i.Key.StartsWith("Ronde ") == false).ToListAsync();
        Assert.NotEmpty(rounds);

        var problems = new List<string>();
        foreach (var round in rounds.Select(r => QuestionEngine.Parse<MakelaarData>(r.Data)))
        {
            var missing = round.Portfolio.Where(p => !fiches.ContainsKey(p)).ToList();
            if (missing.Count > 0) { problems.Add($"{round.Title}: geen fiche voor {string.Join(", ", missing)}"); continue; }

            bool Fits(MakelaarCall c, string name) => c.Eisen.All(e => QuestionRules.MakelaarFits(e, fiches[name]) != false);
            foreach (var c in round.Calls)
            {
                if (!Fits(c, c.Answer)) problems.Add($"{round.Title} / {c.Club}: {c.Answer} voldoet niet aan alle eisen");
                if (c.Eisen.All(e => QuestionRules.MakelaarFits(e, fiches[c.Answer]) is not null)
                    && round.Portfolio.Where(p => p != c.Answer && Fits(c, p)).ToList() is { Count: > 0 } others)
                    problems.Add($"{round.Title} / {c.Club}: ook {string.Join(", ", others)} past");
                if (c.Decoy is { } decoy && Fits(c, decoy)) problems.Add($"{round.Title} / {c.Club}: de lokker {decoy} past ook");
            }
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    public void Dispose() => _t.Dispose();
}
