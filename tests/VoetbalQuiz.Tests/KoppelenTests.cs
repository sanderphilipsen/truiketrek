using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>
/// Koppelen (backlog 048): samenstellen (één oplossing, geen weggever, afstand tussen getallen), de controles, de punten
/// met de snelheid, het spelen in de daily en dat de koppeling pas na het insturen zichtbaar is.
/// </summary>
public sealed class KoppelenTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly string _me;

    /// <summary>Een thema met 12 paren, waarvan een paar met hetzelfde getal rechts (zoals rugnummer 10 bij Rugnummers).</summary>
    private static KoppelenData Thema(int i) => new($"Testthema {i}", "Welk nummer?", "Speler", "Nummer",
        [.. new[] { 7, 10, 10, 10, 4, 9, 13, 17, 22, 1, 5, 8 }.Select((n, k) => new KoppelenPaar($"Speler {(char)('A' + k)}{i}", n.ToString(), $"Club {k}"))],
        Numeric: true);

    public KoppelenTests()
    {
        for (var i = 0; i < 4; i++)
        {
            var data = QuestionEngine.Serialize(Thema(i));
            _t.Db.QuizItems.Add(new QuizItem
            {
                Type = QuestionType.Koppelen, Key = QuestionEngine.KeyFor(QuestionType.Koppelen, data), Data = data,
                Status = PlayerStatus.Approved, Difficulty = 1 + i,
            });
        }
        var user = new AppUser { UserName = "koppelaar" };
        _t.Db.Users.Add(user);
        _t.Db.SaveChanges();
        _me = user.Id;
    }

    public void Dispose() => _t.Dispose();

    private async Task<QuestionState> StartAsync()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Koppelen)]); // 17/10/2026 is een zaterdag
        return await _t.Quiz.StartAsync(_me, 1);
    }

    /// <summary>De set van vraag 1 zoals ze in de reeks ligt.</summary>
    private Koppelingen.Set Set() =>
        Koppelingen.Decode(_t.Db.DailyQuestions.Single(q => q.Number == 1 && q.Type == QuestionType.Koppelen).Choices);

    private sealed class Poging : AttemptState;

    [Fact]
    public void Compose_draws_five_pairs_with_exactly_one_solution()
    {
        for (var seed = 0; seed < 300; seed++)
        {
            var set = Koppelingen.Decode(Koppelingen.Compose(Thema(seed % 3), new Random(seed)));
            Assert.Equal(QuestionRules.KoppelenPairs, set.Left.Count);
            Assert.Equal(QuestionRules.KoppelenPairs, set.Right.Count);
            // Elk getal rechts één keer (dus hoogstens één nummer 10), elk kaartje links één keer.
            Assert.Equal(set.Right.Count, set.Right.Select(r => r.Text).Distinct().Count());
            Assert.Equal(set.Left.Count, set.Left.Select(l => l.Text).Distinct().Count());
            // De oplossing is een permutatie: elk kaartje rechts hoort bij precies één kaartje links.
            Assert.Equal(Enumerable.Range(0, set.Right.Count), set.Answer.Order());
            // Bij getallen staat de rechterkolom van klein naar groot.
            Assert.Equal(set.Right.Select(r => int.Parse(r.Text)).Order(), set.Right.Select(r => int.Parse(r.Text)));
            // En nooit alle paren recht tegenover elkaar.
            Assert.NotEqual(Enumerable.Range(0, set.Left.Count), set.Answer);
        }
    }

    [Fact]
    public void Compose_keeps_numbers_apart_when_the_theme_asks_for_it()
    {
        var d = new KoppelenData("Interlands", "Hoeveel?", "Speler", "Interlands",
            [.. new[] { 157, 140, 135, 127, 126, 115, 109, 96, 94, 93, 89, 87, 86, 85, 84, 83, 82, 81, 70, 64 }
                .Select((n, k) => new KoppelenPaar($"S{k}", n.ToString()))], Numeric: true, MinGap: 5);
        for (var seed = 0; seed < 200; seed++)
        {
            var numbers = Koppelingen.Decode(Koppelingen.Compose(d, new Random(seed))).Right.Select(r => int.Parse(r.Text)).ToList();
            Assert.Equal(QuestionRules.KoppelenPairs, numbers.Count);
            Assert.All(numbers.Zip(numbers.Skip(1)), p => Assert.True(p.Second - p.First >= 5, $"seed {seed}: {string.Join(", ", numbers)}"));
        }
    }

    [Fact]
    public void A_set_survives_texts_with_spaces_and_no_sub()
    {
        var set = new Koppelingen.Set([new("Kevin De Bruyne", "Manchester City (2015–2025)"), new("Lionel Messi")],
            [new("10"), new("17")], [1, 0]);
        var back = Koppelingen.Decode(Koppelingen.Encode(set));
        Assert.Equal("Kevin De Bruyne", back.Left[0].Text);
        Assert.Equal("Manchester City (2015–2025)", back.Left[0].Sub);
        Assert.Null(back.Left[1].Sub);
        Assert.Equal(["10", "17"], back.Right.Select(r => r.Text));
        Assert.Equal([1, 0], back.Answer);
    }

    [Theory]
    [InlineData(5, 0, 250)]
    [InlineData(3, 0, 150)]
    [InlineData(1, 0, 50)]
    [InlineData(0, 0, 0)]
    [InlineData(5, 999, 125)] // traag is de helft
    [InlineData(3, 999, 75)]
    public void Fifty_per_pair_times_the_speed(int right, double elapsed, int points) =>
        Assert.Equal(points, QuestionRules.KoppelenPoints(right, elapsed));

    [Fact]
    public void Four_rounds_of_250_are_one_whole_day()
    {
        var info = QuestionTypes.Get(QuestionType.Koppelen);
        Assert.True(info.Alone);
        Assert.Equal(4, info.PerDay);
        Assert.Equal(250, info.MaxPoints);
        Assert.Equal(QuestionTypes.DayMaxPoints, info.PerDay * info.MaxPoints);
        Assert.Equal(QuestionRules.KoppelenPairs * QuestionRules.KoppelenPointsPerPair, info.MaxPoints);
        // Een dag op zich: niet in een mix, wel in de weekplanning, met deelpunten.
        Assert.Equal([QuestionType.Snelvuur], QuestionTypes.Mix([QuestionType.Koppelen, QuestionType.Snelvuur]).Keys);
        Assert.Equal(4, QuestionTypes.Mix([QuestionType.Koppelen])[QuestionType.Koppelen]);
        Assert.True(QuestionTypes.InWeekPlanning(QuestionType.Koppelen));
        Assert.True(QuestionRules.PartialScores(QuestionType.Koppelen));
        Assert.Equal(2, QuestionTypes.ItemsFor(QuestionType.Koppelen, 4));
    }

    [Fact]
    public void ParseGuess_needs_one_entry_per_left_card_within_the_column()
    {
        var set = new Koppelingen.Set([new("A"), new("B"), new("C")], [new("1"), new("2"), new("3")], [2, 0, 1]);
        Assert.Equal([2, 0, -1], Koppelingen.ParseGuess(set, "2,0,-1"));
        Assert.Equal([1, 1, 1], Koppelingen.ParseGuess(set, "1,1,1")); // dubbel mag, hoogstens één is juist
        // Een ongeldige waarde is een los kaartje (fout); de rest van het antwoord blijft staan.
        Assert.Equal([2, 0, -1], Koppelingen.ParseGuess(set, "2,0,3"));
        Assert.Equal([2, 0, -1], Koppelingen.ParseGuess(set, "2,0,x"));
        Assert.Equal([2, 0, -1], Koppelingen.ParseGuess(set, "2,0,-7"));
        // Niet één waarde per kaartje: geen antwoord op deze set.
        Assert.Null(Koppelingen.ParseGuess(set, "2,0"));
        Assert.Null(Koppelingen.ParseGuess(set, "2,0,1,1"));
        Assert.Null(Koppelingen.ParseGuess(set, ""));
        Assert.Equal(1, Koppelingen.Right(set, [1, 1, 1]));
    }

    [Fact]
    public void Problems_catch_small_pools_doubles_leaks_and_non_numbers()
    {
        Assert.Empty(Koppelingen.Problems(Thema(0)));
        var d = Thema(0);
        Assert.Contains(Koppelingen.Problems(d with { Pairs = d.Pairs.Take(6).ToList() }), p => p.Contains("minstens"));
        Assert.Contains(Koppelingen.Problems(d with { Pairs = [.. d.Pairs, d.Pairs[0]] }), p => p.Contains("twee keer"));
        Assert.Contains(Koppelingen.Problems(d with { Theme = " " }), p => p.Contains("thema"));
        Assert.Contains(Koppelingen.Problems(d with { Pairs = [.. d.Pairs.Skip(1), new("A|B", "3")] }), p => p.Contains("\"|\""));
        Assert.Contains(Koppelingen.Problems(d with { Pairs = [.. d.Pairs.Skip(1), new("Nieuw", "tien")] }), p => p.Contains("geen getal"));
        var stadions = new KoppelenData("Stadions", "Waar?", "Club", "Stadion",
            [.. Enumerable.Range(0, 10).Select(i => new KoppelenPaar($"Club {i}", $"Arena {i}")), new("Charleroi", "Stade du Pays de Charleroi")]);
        Assert.Contains(Koppelingen.Problems(stadions), p => p.Contains("verraden") && p.Contains("Charleroi"));
        // Te weinig verschillende kaartjes rechts voor een set met één oplossing.
        var same = new KoppelenData("Zelfde", "?", "L", "R", [.. Enumerable.Range(0, 10).Select(i => new KoppelenPaar($"L{i}", (i % 3).ToString()))]);
        Assert.Contains(Koppelingen.Problems(same), p => p.Contains("verschillende"));
    }

    [Fact]
    public void Every_theme_in_the_bank_is_valid_and_composes_full_sets()
    {
        var file = Path.Combine(ServerContent.Root, "Data", "questions", "koppelen.json");
        var bank = QuestionEngine.Parse<List<KoppelenData>>(File.ReadAllText(file));
        Assert.True(bank.Count >= 3);
        var problems = new List<string>();
        foreach (var d in bank)
        {
            problems.AddRange(Koppelingen.Problems(d).Select(p => $"{d.Theme}: {p}"));
            for (var seed = 0; seed < 30; seed++)
                if (Koppelingen.Decode(Koppelingen.Compose(d, new Random(seed))) is { Left.Count: var n } && n != QuestionRules.KoppelenPairs)
                    problems.Add($"{d.Theme}: set met {n} paren");
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems.Distinct().Take(20)));
    }

    [Fact]
    public async Task While_playing_both_columns_show_but_not_the_links()
    {
        var s = await StartAsync();
        var k = s.View!.Koppelen!;
        Assert.Equal(QuestionRules.KoppelenPairs, k.Left.Count);
        Assert.Equal(QuestionRules.KoppelenPairs, k.Right.Count);
        Assert.Null(k.Answer);
        Assert.Null(k.Mine);
        Assert.Equal("Welk nummer?", s.View.Prompt);
        Assert.Equal(QuestionRules.KoppelenSeconds, s.TimeLimit);
    }

    [Fact]
    public async Task All_right_and_fast_is_a_hundred()
    {
        await StartAsync();
        var set = Set();
        var done = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.KoppelenGuess(set.Answer));
        Assert.True(done.Result!.Correct);
        Assert.Equal(250, done.Result.Points);
        Assert.Equal($"{QuestionRules.KoppelenPairs} van de {QuestionRules.KoppelenPairs} juist gekoppeld", done.Result.Explanation);
        Assert.Equal(set.Answer, done.Result.Koppelen!.Answer);
        Assert.Equal(set.Answer, done.Result.Koppelen.Mine);
        Assert.All(done.Result.AllHints, h => Assert.StartsWith("✅", h));
    }

    [Fact]
    public async Task Two_swapped_is_three_right_and_partial()
    {
        await StartAsync();
        var set = Set();
        var picks = set.Answer.ToList();
        (picks[0], picks[1]) = (picks[1], picks[0]);
        var done = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.KoppelenGuess(picks));
        Assert.False(done.Result!.Correct);
        Assert.Equal(150, done.Result.Points);
        Assert.True(QuestionRules.IsPartial(false, done.Result.Points, QuestionType.Koppelen));
        Assert.Contains("(jij: ", done.Result.AllHints[0]);
    }

    [Fact]
    public async Task Loose_cards_are_wrong_and_waiting_costs_points()
    {
        await StartAsync();
        var set = Set();
        _t.Clock.Advance(TimeSpan.FromSeconds(QuestionRules.KoppelenSeconds / 2 + GameRules.LatencyGraceSeconds));
        var picks = set.Answer.Select((a, i) => i < 3 ? a : QuestionRules.KoppelenNone).ToList();
        var done = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.KoppelenGuess(picks));
        Assert.Equal(QuestionRules.KoppelenPoints(3, QuestionRules.KoppelenSeconds / 2 + GameRules.LatencyGraceSeconds), done.Result!.Points);
        Assert.Equal(113, done.Result.Points); // 3 × 50 × 75 %
        Assert.Contains("(niet gekoppeld)", done.Result.AllHints[3]);
    }

    [Fact]
    public async Task A_guess_that_does_not_fit_the_set_changes_nothing()
    {
        await StartAsync();
        var bad = await _t.Quiz.GuessAsync(_me, 1, "0,1");
        Assert.Null(bad.Result);
        Assert.Null(bad.View!.Koppelen!.Answer);
        var set = Set();
        var done = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.KoppelenGuess(set.Answer));
        Assert.Equal(250, done.Result!.Points);
    }

    [Fact]
    public async Task A_second_send_changes_nothing()
    {
        await StartAsync();
        var set = Set();
        var wrong = set.Answer.Select(_ => QuestionRules.KoppelenNone).ToList();
        var first = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.KoppelenGuess(wrong));
        Assert.Equal(0, first.Result!.Points);
        var second = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.KoppelenGuess(set.Answer));
        Assert.Equal(0, second.Result!.Points);
        Assert.False(second.Result.Correct);
        Assert.Equal(wrong, second.Result.Koppelen!.Mine);
    }

    [Fact]
    public async Task Time_up_without_sending_is_zero_and_shows_the_answer()
    {
        var state = await StartAsync();
        _t.Clock.Advance(TimeSpan.FromSeconds(state.TimeLimit + 2));
        var after = await _t.Quiz.GetStateAsync(_me, 1);
        Assert.Equal(0, after.Result!.Points);
        Assert.True(after.Result.TimedOut);
        Assert.Null(after.Result.Koppelen!.Mine);
        Assert.Equal(Set().Answer, after.Result.Koppelen.Answer);
    }

    [Fact]
    public async Task Two_themes_fill_a_day_and_a_theme_draws_other_cards_the_second_time()
    {
        // Twee thema's in review en twee goedgekeurde: enkel de goedgekeurde spelen, elk twee rondes.
        foreach (var item in _t.Db.QuizItems.Where(i => i.Type == QuestionType.Koppelen).OrderBy(i => i.Id).Take(2))
            item.Status = PlayerStatus.Review;
        await _t.Db.SaveChangesAsync();
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Koppelen)]);
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        var rounds = challenge.Questions.Where(q => q.Type == QuestionType.Koppelen).ToList();
        Assert.Equal(QuestionRules.KoppelenRounds, rounds.Count);
        var approved = _t.Db.QuizItems.Where(i => i.Type == QuestionType.Koppelen && i.Status == PlayerStatus.Approved).Select(i => i.Id).ToList();
        Assert.All(rounds, q => Assert.Contains(q.QuizItemId!.Value, approved));
        foreach (var theme in rounds.GroupBy(q => q.QuizItemId))
        {
            Assert.Equal(QuestionRules.KoppelenPerThema, theme.Count());
            var cards = theme.Select(q => Koppelingen.Decode(q.Choices).Left.Select(l => l.Text).ToList()).ToList();
            Assert.Empty(cards[0].Intersect(cards[1]));
        }
    }

    [Fact]
    public async Task A_day_is_four_rounds_from_four_themes_when_there_are_enough()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Koppelen)]);
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        var questions = challenge.Questions.Where(q => q.Type == QuestionType.Koppelen).ToList();
        Assert.Equal(QuestionRules.KoppelenRounds, questions.Count);
        Assert.Equal(questions.Count, challenge.Questions.Count);
        Assert.All(questions, q => Assert.Equal(QuestionRules.KoppelenPairs, Koppelingen.Decode(q.Choices).Left.Count));
        Assert.Equal(questions.Count, questions.Select(q => q.QuizItemId).Distinct().Count());
    }

    [Fact]
    public void Points_when_stopped_without_sending_are_zero()
    {
        var set = new Koppelingen.Set([new("A"), new("B")], [new("1"), new("2")], [1, 0]);
        Assert.Equal(0, Koppelingen.Points(set, new Poging()));
        Assert.Equal(100, Koppelingen.Points(set, new Poging { Found = [1, 0], Skipped = [0] }));
    }
}
