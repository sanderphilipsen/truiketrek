using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>
/// De Weegschaal: samenstellen (nooit gelijk, binnen de grens, vormen), de controles, de punten per weegschaal met de
/// pauze ertussen, het spelen in de daily en dat de getallen pas na de tik zichtbaar zijn.
/// </summary>
public sealed class WeegschaalTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly string _me;

    /// <summary>Een maatstaf met 20 spelers: een paar uitschieters en veel middenmoters.</summary>
    private static WeegschaalData Maatstaf(int i) => new($"Wie heeft samen de meeste testpunten {i}?", "punten",
        [.. new double[] { 150, 120, 98, 91, 80, 77, 70, 64, 58, 55, 50, 47, 41, 39, 33, 30, 27, 22, 18, 12 }
            .Select((v, n) => new WeegschaalSpeler($"Speler {(char)('A' + n)}{i}", v + i))]);

    public WeegschaalTests()
    {
        for (var i = 0; i < 12; i++)
        {
            var data = QuestionEngine.Serialize(Maatstaf(i));
            _t.Db.QuizItems.Add(new QuizItem
            {
                Type = QuestionType.Weegschaal, Key = QuestionEngine.KeyFor(QuestionType.Weegschaal, data), Data = data,
                Status = PlayerStatus.Approved, Difficulty = 1 + i % 5,
            });
        }
        var user = new AppUser { UserName = "weger" };
        _t.Db.Users.Add(user);
        _t.Db.SaveChanges();
        _me = user.Id;
    }

    private async Task<QuestionState> StartAsync()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Weegschaal)]); // 17/10/2026 is een zaterdag
        return await _t.Quiz.StartAsync(_me, 1);
    }

    /// <summary>De weegschalen van vraag 1 zoals ze in de reeks liggen.</summary>
    private List<Weegschalen.Schaal> Scales() =>
        Weegschalen.Decode(_t.Db.DailyQuestions.Single(q => q.Number == 1 && q.Type == QuestionType.Weegschaal).Choices);

    private sealed class Poging : AttemptState;

    [Fact]
    public void Compose_makes_three_scales_with_a_clear_but_close_difference()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var scales = Weegschalen.Decode(Weegschalen.Compose(Maatstaf(seed % 7), new Random(seed)));
            Assert.Equal(QuestionRules.WeegschaalScales, scales.Count);
            foreach (var s in scales)
            {
                Assert.True(QuestionRules.WeegschaalFair(s.LeftTotal, s.RightTotal), $"seed {seed}: {s.LeftTotal} tegen {s.RightTotal}");
                Assert.True(Math.Abs(s.LeftTotal - s.RightTotal) >= QuestionRules.WeegschaalMinDifference);
                var sizes = new[] { s.Left.Count, s.Right.Count }.Order().ToArray();
                Assert.Contains((sizes[0], sizes[1]), QuestionRules.WeegschaalShapes);
            }
        }
    }

    [Theory]
    [InlineData(100, 75, true)]    // 25: net genoeg
    [InlineData(100, 76, false)]   // 24: te weinig
    [InlineData(300, 250, true)]   // 50 binnen max(15 % van 300, 50)
    [InlineData(150, 99, false)]   // 51: te veel bij een kleine kant
    [InlineData(500, 426, true)]   // 74 = 14,8 % van 500
    [InlineData(500, 420, false)]  // 80 = 16 %
    public void The_difference_is_at_least_25_and_not_a_walkover(double heavy, double light, bool fair)
    {
        Assert.Equal(fair, QuestionRules.WeegschaalFair(heavy, light));
        Assert.Equal(fair, QuestionRules.WeegschaalFair(light, heavy));
    }

    [Fact]
    public void Every_maatstaf_in_the_bank_is_valid_and_gives_fair_scales()
    {
        var file = Path.Combine(ServerContent.Root, "Data", "questions", "weegschaal.json");
        var bank = QuestionEngine.Parse<List<WeegschaalData>>(File.ReadAllText(file));
        Assert.NotEmpty(bank);
        var problems = new List<string>();
        foreach (var d in bank)
        {
            problems.AddRange(Weegschalen.Problems(d).Select(p => $"{d.Question}: {p}"));
            for (var seed = 0; seed < 30; seed++)
                foreach (var s in Weegschalen.Decode(Weegschalen.Compose(d, new Random(seed))))
                    if (!QuestionRules.WeegschaalFair(s.LeftTotal, s.RightTotal))
                        problems.Add($"{d.Question}: {s.LeftTotal} tegen {s.RightTotal}");
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems.Distinct().Take(20)));
    }

    [Fact]
    public void Compose_uses_every_shape_and_puts_the_small_side_left_and_right()
    {
        var seen = new HashSet<(int, int)>();
        for (var seed = 0; seed < 200; seed++)
            foreach (var s in Weegschalen.Decode(Weegschalen.Compose(Maatstaf(1), new Random(seed))))
                seen.Add((s.Left.Count, s.Right.Count));
        Assert.Contains((3, 3), seen);
        Assert.Contains((1, 3), seen);
        Assert.Contains((3, 1), seen);
        Assert.Contains((2, 4), seen);
        Assert.Contains((4, 2), seen);
    }

    [Fact]
    public void With_enough_players_no_name_comes_back_within_one_question()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            var names = Weegschalen.Decode(Weegschalen.Compose(Maatstaf(2), new Random(seed)))
                .SelectMany(s => s.Left.Concat(s.Right)).Select(p => p.Name).ToList();
            Assert.Equal(names.Count, names.Distinct().Count());
        }
    }

    [Fact]
    public void Even_a_small_flat_list_never_gives_equal_totals()
    {
        // Twaalf spelers met bijna dezelfde getallen: binnen de grens lukt altijd, gelijk nooit.
        var flat = new WeegschaalData("Wie?", "x", [.. Enumerable.Range(0, 12).Select(i => new WeegschaalSpeler($"S{i}", 10 + i % 2))]);
        for (var seed = 0; seed < 100; seed++)
            Assert.All(Weegschalen.Decode(Weegschalen.Compose(flat, new Random(seed))), s => Assert.NotEqual(s.LeftTotal, s.RightTotal));
    }

    [Fact]
    public void The_scales_survive_names_with_spaces_and_decimal_values()
    {
        List<Weegschalen.Schaal> scales =
        [
            new([new("Kevin De Bruyne", 76.5)], [new("Romelu Lukaku", 84.7), new("Eden Hazard", 100)]),
        ];
        var back = Weegschalen.Decode(Weegschalen.Encode(scales));
        Assert.Equal("Kevin De Bruyne", back[0].Left[0].Name);
        Assert.Equal(76.5, back[0].Left[0].Value);
        Assert.Equal(184.7, back[0].RightTotal, 6);
        Assert.Equal(QuestionRules.WeegschaalRight, back[0].Heavier);
    }

    [Fact]
    public void Problems_catch_too_few_players_doubles_and_missing_texts()
    {
        Assert.Empty(Weegschalen.Problems(Maatstaf(0)));
        var d = Maatstaf(0);
        Assert.Contains(Weegschalen.Problems(d with { Players = d.Players.Take(5).ToList() }), p => p.Contains("minstens"));
        Assert.Contains(Weegschalen.Problems(d with { Players = [.. d.Players, d.Players[0]] }), p => p.Contains("twee keer"));
        Assert.Contains(Weegschalen.Problems(d with { Question = " " }), p => p.Contains("vraag"));
        Assert.Contains(Weegschalen.Problems(d with { Unit = "" }), p => p.Contains("eenheid"));
        Assert.Contains(Weegschalen.Problems(d with { Players = [.. d.Players.Skip(1), new("A|B", 3)] }), p => p.Contains("\"|\""));
        Assert.Contains(Weegschalen.Problems(d with { Players = [.. d.Players.Skip(1), new("Min", -1)] }), p => p.Contains("negatief"));
    }

    [Fact]
    public void The_scales_add_up_to_a_hundred_and_slow_is_half()
    {
        Assert.Equal(QuestionTypes.Get(QuestionType.Weegschaal).MaxPoints,
            Enumerable.Range(0, QuestionRules.WeegschaalScales).Sum(QuestionRules.WeegschaalScaleMax));
        Assert.Equal(34, QuestionRules.WeegschaalPoints(0, 0));
        Assert.Equal(33, QuestionRules.WeegschaalPoints(1, 0));
        Assert.Equal(17, QuestionRules.WeegschaalPoints(0, QuestionRules.WeegschaalScaleSeconds + GameRules.LatencyGraceSeconds));
        Assert.Equal(17, QuestionRules.WeegschaalPoints(2, 999));
    }

    [Fact]
    public void The_pause_after_a_scale_does_not_count_for_the_next()
    {
        // Tikken op 3 s, 6 s en 20 s: de tweede weegschaal duurde 6 − 3 − de pauze, de derde 20 − 6 − de pauze.
        var a = new Poging { Found = [0, 0, 0], Skipped = [30, 60, 200] };
        Assert.Equal(3, Weegschalen.SecondsOn(a, 0), 6);
        Assert.Equal(3 - QuestionRules.WeegschaalRevealSeconds, Weegschalen.SecondsOn(a, 1), 6);
        Assert.Equal(14 - QuestionRules.WeegschaalRevealSeconds, Weegschalen.SecondsOn(a, 2), 6);
        Assert.Equal(QuestionRules.WeegschaalScales * QuestionRules.WeegschaalScaleSeconds
                     + (QuestionRules.WeegschaalScales - 1) * QuestionRules.WeegschaalRevealSeconds, QuestionRules.WeegschaalSeconds);
    }

    [Fact]
    public async Task While_playing_only_the_names_of_the_current_scale_are_shown()
    {
        var s = await StartAsync();
        var w = s.View!.Weegschaal!;
        Assert.Equal(1, w.Scale);
        Assert.Equal(QuestionRules.WeegschaalScales, w.Scales);
        Assert.Empty(w.Done);
        Assert.All(w.Current!.Left.Concat(w.Current.Right), n => Assert.Null(n.Value));
        Assert.Null(w.Current.Heavier);
        Assert.Null(w.Current.LeftTotal);
        Assert.Equal(QuestionRules.WeegschaalSeconds, s.TimeLimit);
        Assert.StartsWith("Wie heeft samen de meeste testpunten", s.View.Prompt);
    }

    [Fact]
    public async Task A_tap_weighs_the_scale_and_shows_the_next()
    {
        await StartAsync();
        var scales = Scales();
        var tap = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.WeegschaalGuess(1, scales[0].Heavier));
        Assert.Null(tap.Result);
        var w = tap.View!.Weegschaal!;
        Assert.Equal(2, w.Scale);
        var done = Assert.Single(w.Done);
        Assert.Equal(scales[0].Heavier, done.Heavier);
        Assert.Equal(scales[0].LeftTotal, done.LeftTotal);
        Assert.All(done.Left.Concat(done.Right), n => Assert.NotNull(n.Value));
        Assert.Equal(34, done.Points);
        Assert.Equal(34, w.PointsNow);
        Assert.All(w.Current!.Left, n => Assert.Null(n.Value));
    }

    [Fact]
    public async Task A_double_tap_or_a_tap_for_another_scale_does_nothing()
    {
        await StartAsync();
        var scales = Scales();
        await _t.Quiz.GuessAsync(_me, 1, QuestionRules.WeegschaalGuess(1, scales[0].Heavier));
        var again = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.WeegschaalGuess(1, 1 - scales[0].Heavier));
        Assert.Single(again.View!.Weegschaal!.Done);
        Assert.Equal(scales[0].Heavier, again.View.Weegschaal.Done[0].Pick);
        var ahead = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.WeegschaalGuess(3, 0));
        Assert.Single(ahead.View!.Weegschaal!.Done);
        var nonsense = await _t.Quiz.GuessAsync(_me, 1, "2:7");
        Assert.Single(nonsense.View!.Weegschaal!.Done);
    }

    [Fact]
    public async Task Three_right_and_fast_is_a_hundred()
    {
        await StartAsync();
        var scales = Scales();
        QuestionState last = null!;
        for (var i = 0; i < scales.Count; i++)
            last = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.WeegschaalGuess(i + 1, scales[i].Heavier));
        Assert.True(last.Result!.Correct);
        Assert.Equal(100, last.Result.Points);
        Assert.Equal($"{QuestionRules.WeegschaalScales} van de {QuestionRules.WeegschaalScales} weegschalen juist", last.Result.Explanation);
        Assert.All(last.Result.Weegschaal!.Done, s => Assert.Equal(s.Heavier, s.Pick));
    }

    [Fact]
    public async Task One_wrong_scale_still_counts_the_others_as_partial()
    {
        await StartAsync();
        var scales = Scales();
        await _t.Quiz.GuessAsync(_me, 1, QuestionRules.WeegschaalGuess(1, scales[0].Heavier));
        await _t.Quiz.GuessAsync(_me, 1, QuestionRules.WeegschaalGuess(2, 1 - scales[1].Heavier));
        var last = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.WeegschaalGuess(3, scales[2].Heavier));
        Assert.False(last.Result!.Correct);
        Assert.Equal(34 + 33, last.Result.Points);
        Assert.True(QuestionRules.IsPartial(false, last.Result.Points, QuestionType.Weegschaal));
        Assert.Equal(0, last.Result.Weegschaal!.Done[1].Points);
        Assert.Contains("❌", last.Result.AllHints[1]);
    }

    [Fact]
    public async Task Waiting_costs_points_but_a_right_scale_is_never_worth_less_than_half()
    {
        await StartAsync();
        var scales = Scales();
        _t.Clock.Advance(TimeSpan.FromSeconds(QuestionRules.WeegschaalScaleSeconds + GameRules.LatencyGraceSeconds));
        var tap = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.WeegschaalGuess(1, scales[0].Heavier));
        Assert.Equal(17, tap.View!.Weegschaal!.Done[0].Points);
    }

    [Fact]
    public async Task A_day_composes_every_question_once_for_everyone()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Weegschaal)]);
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        var questions = challenge.Questions.Where(q => q.Type == QuestionType.Weegschaal).ToList();
        Assert.Equal(10, questions.Count);
        Assert.All(questions, q => Assert.Equal(QuestionRules.WeegschaalScales, Weegschalen.Decode(q.Choices).Count));
        Assert.Equal(10, questions.Select(q => q.QuizItemId).Distinct().Count());
    }

    [Fact]
    public async Task With_few_maatstaven_each_one_carries_two_questions_with_other_players()
    {
        foreach (var item in _t.Db.QuizItems.Where(i => i.Type == QuestionType.Weegschaal).OrderBy(i => i.Id).Skip(5))
            item.Status = PlayerStatus.Rejected;
        _t.Db.SaveChanges();

        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Weegschaal)]);
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        var questions = challenge.Questions.Where(q => q.Type == QuestionType.Weegschaal).ToList();
        Assert.Equal(10, questions.Count);
        Assert.All(questions.GroupBy(q => q.QuizItemId), g => Assert.Equal(QuestionRules.WeegschaalPerMaatstaf, g.Count()));
        foreach (var pair in questions.GroupBy(q => q.QuizItemId))
        {
            var names = pair.Select(q => Weegschalen.Decode(q.Choices).SelectMany(s => s.Left.Concat(s.Right)).Select(p => p.Name).ToHashSet()).ToList();
            // 20 spelers: enkel wie echt niet anders kan, komt terug.
            var overlap = names[0].Intersect(names[1]).Count();
            Assert.True(overlap <= Math.Max(0, names[0].Count + names[1].Count - 20), $"{overlap} namen dubbel");
        }
    }

    [Fact]
    public async Task A_played_question_keeps_its_numbers_when_the_maatstaf_is_updated()
    {
        await StartAsync();
        var before = Scales();
        var q = _t.Db.DailyQuestions.Single(x => x.Number == 1 && x.Type == QuestionType.Weegschaal);
        var item = _t.Db.QuizItems.Find(q.QuizItemId)!;
        var d = QuestionEngine.Parse<WeegschaalData>(item.Data);
        item.Data = QuestionEngine.Serialize(d with { Players = d.Players.Select(p => p with { Value = p.Value + 1000 }).ToList() });
        _t.Db.SaveChanges();

        var tap = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.WeegschaalGuess(1, before[0].Heavier));
        Assert.Equal(before[0].LeftTotal, tap.View!.Weegschaal!.Done[0].LeftTotal);
    }

    public void Dispose() => _t.Dispose();
}
