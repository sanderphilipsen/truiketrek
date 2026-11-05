using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>Eindstand: welke plaats het gat kan zijn, de keuzes, ploegnamen herkennen, de controles, de hulplijn en de punten.</summary>
public sealed class EindstandTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly string _me;

    private static EindstandData Competitie(int i) => new("Testcompetitie", $"{2000 + i}-{i + 1:00}", QuestionRules.EindstandCompetitie,
        [new("Alfa", 80), new("Bravo", 75), new("Charlie", 70), new("Delta", 60), new("Echo", 55), new("Foxtrot", 50)],
        ["Golf", "Hotel", "India", "Juliet"]);

    private static readonly EindstandData Groep = new("WK 2018", "groep G", QuestionRules.EindstandEindronde,
        [new("België", 9), new("Engeland", 6), new("Tunesië", 3), new("Panama", 0)], ["Japan", "Senegal", "Colombia"]);

    private static readonly EindstandData Kwalificatie = new("Kwalificatie WK 2018", "groep H", QuestionRules.EindstandKwalificatie,
        [new("België", 28), new("Griekenland", 19), new("Bosnië en Herzegovina", 17, ["Bosnië"]), new("Estland", 11), new("Cyprus", 10), new("Gibraltar", 0)],
        ["Montenegro", "Slovenië", "Albanië"]);

    public EindstandTests()
    {
        for (var i = 0; i < 12; i++)
        {
            var data = QuestionEngine.Serialize(Competitie(i));
            _t.Db.QuizItems.Add(new QuizItem
            {
                Type = QuestionType.Eindstand, Key = QuestionEngine.KeyFor(QuestionType.Eindstand, data), Data = data,
                Status = PlayerStatus.Approved, Difficulty = 1 + i % 5,
            });
        }
        var user = new AppUser { UserName = "stand" };
        _t.Db.Users.Add(user);
        _t.Db.SaveChanges();
        _me = user.Id;
    }

    private async Task<QuestionState> StartAsync()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Eindstand)]); // 17/10/2026 is een zaterdag
        return await _t.Quiz.StartAsync(_me, 1);
    }

    private string Answer() => _t.Db.DailyQuestions.Single(q => q.Number == 1 && q.Type == QuestionType.Eindstand) is var q
        ? QuestionEngine.Parse<EindstandData>(_t.Db.QuizItems.Find(q.QuizItemId)!.Data).Rows[q.Blanks[0]].Team
        : "";

    [Fact]
    public void Every_place_of_a_league_can_be_the_gap()
    {
        Assert.Equal([0, 1, 2, 3, 4, 5], Eindstanden.Gaps(Competitie(1)));
    }

    [Fact]
    public void Belgium_is_never_the_gap_in_a_group()
    {
        Assert.Equal([1, 2, 3], Eindstanden.Gaps(Groep));
    }

    [Fact]
    public void A_qualifying_group_only_hides_the_top_three_and_never_Belgium()
    {
        Assert.Equal([1, 2], Eindstanden.Gaps(Kwalificatie));
        for (var seed = 0; seed < 20; seed++)
            Assert.Contains(Eindstanden.PickGap(Kwalificatie, new Random(seed)), new[] { 1, 2 });
    }

    [Fact]
    public void The_choices_hold_the_answer_and_decoys_that_are_not_in_the_table()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var choices = Eindstanden.PickChoices(Groep, 2, new Random(seed));
            Assert.Equal(QuestionRules.GatChoices, choices.Count);
            Assert.Contains("Tunesië", choices);
            Assert.Equal(choices.Count, choices.Distinct().Count());
            Assert.DoesNotContain(choices, c => c is "België" or "Engeland" or "Panama");
        }
    }

    /// <summary>"Ierland" is ook goed voor Noord-Ierland: als lokker zou die tik punten opleveren.</summary>
    [Fact]
    public void A_decoy_that_counts_as_a_team_from_the_table_is_never_a_choice()
    {
        var groep = new EindstandData("EK 2016", "groep C", QuestionRules.EindstandEindronde,
            [new("Duitsland", 7), new("Polen", 7), new("Noord-Ierland", 3), new("Oekraïne", 0)], ["Ierland", "Wales", "IJsland", "Hongarije"]);
        Assert.Contains(Eindstanden.Problems(groep), p => p.Contains("\"Ierland\""));
        for (var seed = 0; seed < 20; seed++)
            Assert.DoesNotContain("Ierland", Eindstanden.PickChoices(groep, 2, new Random(seed)));
    }

    [Fact]
    public async Task A_table_to_review_is_never_played()
    {
        // Twee van de twaalf te keuren: de tien goedgekeurde vullen de dag, de andere twee nooit.
        var review = _t.Db.QuizItems.Where(i => i.Type == QuestionType.Eindstand).OrderBy(i => i.Id).Take(2).ToList();
        foreach (var item in review) item.Status = PlayerStatus.Review;
        await _t.Db.SaveChangesAsync();
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Eindstand)]);
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        Assert.Equal(10, challenge.Questions.Count(q => q.Type == QuestionType.Eindstand));
        Assert.DoesNotContain(challenge.Questions, q => review.Any(r => r.Id == q.QuizItemId));
    }

    [Fact]
    public async Task A_table_in_a_series_keeps_its_teams_but_the_points_may_change()
    {
        await StartAsync();
        var played = _t.Db.DailyQuestions.First(q => q.Type == QuestionType.Eindstand).QuizItemId!.Value;
        var d = QuestionEngine.Parse<EindstandData>(_t.Db.QuizItems.Find(played)!.Data);
        QuizItemEdit Edit(EindstandData data) => new(played, QuestionType.Eindstand, QuestionEngine.Serialize(data), 2, [], [], PlayerStatus.Review, null, null, null, 0);

        await _t.Admin.SaveQuizItemAsync(Edit(d with { Rows = [d.Rows[0] with { Points = 81 }, .. d.Rows.Skip(1)] }), "test");
        var swapped = d with { Rows = [d.Rows[1], d.Rows[0], .. d.Rows.Skip(2)] };
        await Assert.ThrowsAsync<QuizException>(() => _t.Admin.SaveQuizItemAsync(Edit(swapped), "test"));
    }

    [Theory]
    [InlineData("Tottenham Hotspur", "Spurs")]
    [InlineData("Manchester City", "Man City")]
    [InlineData("KRC Genk", "Racing Genk")]
    [InlineData("Bosnië en Herzegovina", "Bosnië")]
    [InlineData("Engeland", "engeland")]
    public void A_team_is_recognised_by_its_usual_names(string team, string guess) =>
        Assert.True(Eindstanden.IsMatch(guess, new EindstandPloeg(team, 0, team.StartsWith("Bosnië") ? ["Bosnië"] : null)), $"{guess} zou {team} moeten zijn");

    [Fact]
    public void A_former_name_in_the_aliases_counts_too()
    {
        var row = new EindstandPloeg("Germinal Beerschot", 50, ["Beerschot"]);
        Assert.True(Eindstanden.IsMatch("GBA", row));
        Assert.True(Eindstanden.IsMatch("Beerschot", row));
        Assert.False(Eindstanden.IsMatch("Antwerp", row));
    }

    [Fact]
    public void The_checks_catch_a_broken_table()
    {
        Assert.Empty(Eindstanden.Problems(Competitie(1)));
        Assert.Empty(Eindstanden.Problems(Kwalificatie));
        Assert.Contains(Eindstanden.Problems(Groep with { Decoys = ["Japan", "Engeland"] }), p => p.Contains("staat al in de tabel"));
        Assert.Contains(Eindstanden.Problems(Groep with { Decoys = ["Japan"] }), p => p.Contains("lokkers"));
        Assert.Contains(Eindstanden.Problems(Groep with { Rows = [.. Groep.Rows.AsEnumerable().Reverse()] }), p => p.Contains("volgorde"));
        Assert.Contains(Eindstanden.Problems(Groep with { Rows = Groep.Rows.Take(3).ToList() }), p => p.Contains("ploegen"));
        Assert.Contains(Eindstanden.Problems(Groep with { Kind = "beker" }), p => p.Contains("soort"));
    }

    /// <summary>De noot staat tijdens het spelen in beeld: ze mag geen ploeg noemen die het gat kan zijn, ook niet met een andere naam.</summary>
    [Fact]
    public void A_note_that_names_a_possible_gap_is_refused()
    {
        Assert.Contains(Eindstanden.Problems(Groep with { Note = "Engeland en Tunesië speelden gelijk" }), p => p.Contains("noot") && p.Contains("Engeland"));
        var genk = new EindstandData("Jupiler Pro League", "2010-11", QuestionRules.EindstandCompetitie,
            [new("KRC Genk", 51), new("Standard", 51), new("Anderlecht", 46), new("Club Brugge", 43)], ["Lokeren", "Gent", "Kortrijk"],
            "Genk werd kampioen");
        Assert.Contains(Eindstanden.Problems(genk), p => p.Contains("KRC Genk"));
        Assert.Contains(Eindstanden.Problems(Kwalificatie with { Note = "Bosnië werd derde" }), p => p.Contains("Bosnië en Herzegovina"));
    }

    [Fact]
    public void A_note_with_places_or_a_team_that_cannot_be_the_gap_is_fine()
    {
        Assert.Empty(Eindstanden.Problems(Groep with { Note = "plaats 2 en 3 gelijk op 6 punten" }));
        Assert.Empty(Eindstanden.Problems(Groep with { Note = "België won alles" }));                 // België is nooit het gat
        Assert.Empty(Eindstanden.Problems(Kwalificatie with { Note = "Cyprus en Estland ver achter" })); // plaats 4–5: nooit het gat
        Assert.Empty(Eindstanden.Problems(Groep with { Note = "Japan was er niet bij" }));              // een lokker mag wel
    }

    /// <summary>Extra goedgekeurde tabellen met deze tags (de tabellen uit de constructor hebben geen tags: buitenlands).</summary>
    private void AddTables(string competition, int count, params string[] tags)
    {
        for (var i = 0; i < count; i++)
        {
            var data = QuestionEngine.Serialize(Competitie(i) with { Competition = competition });
            _t.Db.QuizItems.Add(new QuizItem
            {
                Type = QuestionType.Eindstand, Key = QuestionEngine.KeyFor(QuestionType.Eindstand, data), Data = data,
                Status = PlayerStatus.Approved, Difficulty = 1 + i % 5, Tags = [.. tags],
            });
        }
        _t.Db.SaveChanges();
    }

    private int ForeignIn(DailyChallenge c) =>
        _t.Db.DailyQuestions.Where(q => q.DailyChallengeId == c.Id).Select(q => q.QuizItem!.Tags).ToList()
            .Count(QuestionRules.EindstandBuitenland);

    [Fact]
    public void A_table_is_Belgian_with_a_Belgian_or_Red_Devils_tag()
    {
        Assert.False(QuestionRules.EindstandBuitenland(["jupiler-pro-league", "belgie"]));
        Assert.False(QuestionRules.EindstandBuitenland(["wk", "rode-duivels"]));
        Assert.True(QuestionRules.EindstandBuitenland(["bundesliga", "duitsland"]));
        Assert.True(QuestionRules.EindstandBuitenland([]));
    }

    [Fact]
    public async Task A_daily_has_at_most_two_foreign_tables()
    {
        AddTables("Jupiler Pro League", 10, "jupiler-pro-league", "belgie");
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Eindstand)]);
        var daily = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        Assert.Equal(GameRules.QuestionsPerDay, _t.Db.DailyQuestions.Count(q => q.DailyChallengeId == daily.Id));
        Assert.Equal(QuestionRules.EindstandMaxBuitenland, ForeignIn(daily));
    }

    [Fact]
    public async Task With_too_few_Belgian_tables_the_daily_is_still_full()
    {
        AddTables("Jupiler Pro League", 3, "jupiler-pro-league", "belgie");
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Eindstand)]);
        var daily = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        Assert.Equal(GameRules.QuestionsPerDay, _t.Db.DailyQuestions.Count(q => q.DailyChallengeId == daily.Id));
        Assert.Equal(GameRules.QuestionsPerDay - 3, ForeignIn(daily));
    }

    [Fact]
    public async Task A_special_with_a_foreign_theme_is_not_limited()
    {
        AddTables("Jupiler Pro League", 10, "jupiler-pro-league", "belgie");
        AddTables("Premier League", 10, "premier-league", "verenigd-koninkrijk");
        var id = await _t.Admin.SaveSpecialAsync(new SpecialEdit(0, "eigen", "Premier League-avond", "trophy", "", _t.Quiz.Today, _t.Quiz.Today,
            "premier-league", [], [QuestionType.Eindstand]));
        var special = await _t.Quiz.GetOrCreateSpecialChallengeAsync(id);
        var tags = _t.Db.DailyQuestions.Where(q => q.DailyChallengeId == special.Id).Select(q => q.QuizItem!.Tags).ToList();
        Assert.Equal(GameRules.QuestionsPerDay, tags.Count);
        // Het thema gaat voor: meer Premier League dan de grens.
        Assert.True(tags.Count(t => t.Contains("premier-league")) > QuestionRules.EindstandMaxBuitenland);
    }

    /// <summary>De echte bank: elke tabel is geldig (een gat, genoeg lokkers, de volgorde van de punten).</summary>
    [Fact]
    public void Every_table_in_the_bank_passes_the_checks()
    {
        var file = Path.Combine(ServerContent.Root, "Data", "questions", "eindstand.json");
        if (!File.Exists(file)) return;
        var problems = new List<string>();
        foreach (var e in System.Text.Json.JsonSerializer.Deserialize<List<System.Text.Json.JsonElement>>(File.ReadAllText(file))!)
        {
            var d = QuestionEngine.Parse<EindstandData>(e.GetRawText());
            problems.AddRange(Eindstanden.Problems(d).Select(p => $"{Eindstanden.Title(d)}: {p}"));
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public async Task While_playing_the_gap_has_no_team_and_the_choices_stay_hidden()
    {
        var s = await StartAsync();
        var stand = s.View!.Eindstand!;
        Assert.Equal(6, stand.Rows.Count);
        Assert.Null(stand.Rows.Single(r => r.IsGap).Team);
        Assert.Null(stand.Choices);
        Assert.Equal(QuestionRules.EindstandSeconds, s.TimeLimit);
    }

    [Fact]
    public async Task Typing_the_team_gives_full_speed_points_and_a_wrong_team_costs_five()
    {
        await StartAsync();
        var wrong = await _t.Quiz.GuessAsync(_me, 1, "Zulu");
        Assert.Equal(1, wrong.WrongGuesses);
        Assert.Null(wrong.Result);

        var done = await _t.Quiz.GuessAsync(_me, 1, Answer());
        Assert.True(done.Result!.Correct);
        Assert.Equal(100 - GameRules.WrongGuessPenalty, done.Result.Points);
        Assert.Equal(Answer(), done.Result.Eindstand!.Rows.Single(r => r.IsGap).Team);
    }

    [Fact]
    public async Task The_choices_halve_the_points_and_a_wrong_choice_ends_the_question()
    {
        await StartAsync();
        var asked = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.GatAskChoices);
        var choices = asked.View!.Eindstand!.Choices!;
        Assert.Equal(QuestionRules.GatChoices, choices.Count);
        Assert.Contains(Answer(), choices);

        var wrong = await _t.Quiz.GuessAsync(_me, 1, choices.First(c => c != Answer()));
        Assert.False(wrong.Result!.Correct);
        Assert.Equal(0, wrong.Result.Points);
        Assert.Equal("Met de keuzes: de helft van de punten.", wrong.Result.Explanation);
    }

    [Fact]
    public async Task The_right_choice_gives_half_the_points()
    {
        await StartAsync();
        await _t.Quiz.GuessAsync(_me, 1, QuestionRules.GatAskChoices);
        var done = await _t.Quiz.GuessAsync(_me, 1, Answer());
        Assert.True(done.Result!.Correct);
        Assert.Equal(50, done.Result.Points);
    }

    [Fact]
    public async Task A_day_goes_from_easy_to_hard_by_table_and_place_together()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Eindstand)]);
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        var questions = challenge.Questions.OrderBy(q => q.Number).ToList();
        Assert.Equal(10, questions.Count);
        Assert.All(questions, q => Assert.NotNull(q.Difficulty));
        Assert.Equal(questions.Select(q => q.Difficulty), questions.Select(q => q.Difficulty).Order());
        Assert.All(questions, q => Assert.Equal(QuestionRules.GatChoices, q.Choices.Count));
    }

    [Theory]
    [InlineData(3, 1, 2)]
    [InlineData(3, 3, 3)]
    [InlineData(3, 5, 4)]
    [InlineData(1, 1, 1)]
    [InlineData(5, 6, 5)]
    public void The_champion_is_easier_and_from_fifth_place_it_gets_harder(int table, int place, int difficulty) =>
        Assert.Equal(difficulty, QuestionRules.EindstandDifficulty(table, place));

    [Theory]
    [InlineData(0, 0, false, 100)]
    [InlineData(0, 2, false, 90)]
    [InlineData(0, 0, true, 50)]
    [InlineData(QuestionRules.EindstandSeconds + GameRules.LatencyGraceSeconds, 0, false, 50)]
    public void Points_drop_with_time_and_wrong_teams_and_halve_with_the_choices(double elapsed, int wrong, bool choices, int points) =>
        Assert.Equal(points, QuestionRules.EindstandPoints(elapsed, wrong, choices));

    public void Dispose() => _t.Dispose();
}
