using Microsoft.Extensions.Logging.Abstractions;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>Het Gat: clubregels lezen, het gat kiezen, clubnamen herkennen, de hulplijn en de punten.</summary>
public sealed class GatTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly QuizDbContext _db;
    private readonly string _me;

    /// <summary>Elk pad heeft een eigen speler, maar dezelfde vijf clubs: enkel de middelste drie kunnen een gat zijn.</summary>
    private static CarriereData Path(int i) => new($"Gatspeler {i}", [],
        ["Anderlecht (2005–2008)", "KRC Genk (2008–2011)", "Southampton (2010–2011, huur)", "Tottenham Hotspur (2011–2015)",
         "Standard Luik (2015–2018)", "Club Brugge (2018–)"]);

    public GatTests()
    {
        _db = _t.Db;
        for (var i = 1; i <= 15; i++)
            _db.Players.Add(new Player { Name = $"Speler {i}", Status = PlayerStatus.Approved, Hints = [.. Enumerable.Range(1, 5).Select(h => $"Tip {h}")] });
        for (var i = 0; i < 24; i++)
            _db.QuizItems.Add(new QuizItem { Type = QuestionType.Carriere, Key = $"Gatspeler {i}", Data = QuestionEngine.Serialize(Path(i)), Status = PlayerStatus.Approved });
        // Een paar andere paden, zodat er lokkers te vinden zijn. Te keuren: de daily kiest eerst de goedgekeurde paden.
        string[][] others =
        [
            ["Ajax (2000–2004)", "Everton (2004–2008)", "Celtic (2008–2010)", "Fulham (2010–2012)"],
            ["PSV (2001–2005)", "Arsenal (2005–2009)", "KRC Genk (2009–2011)", "Wolfsburg (2011–2013)"],
            ["Lierse (2002–2004)", "Tottenham Hotspur (2004–2008)", "Aston Villa (2008–2012)", "Lokeren (2012–2014)"],
        ];
        foreach (var (clubs, i) in others.Select((c, i) => (c, i)))
            _db.QuizItems.Add(new QuizItem { Type = QuestionType.Carriere, Key = $"Ander {i}", Data = QuestionEngine.Serialize(new CarriereData($"Ander {i}", [], [.. clubs])), Status = PlayerStatus.Review });
        var user = new AppUser { UserName = "gat" };
        _db.Users.Add(user);
        _db.SaveChanges();
        _me = user.Id;
    }

    private async Task<QuestionState> StartAsync()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Gat)]); // 17/10/2026 is een zaterdag
        return await _t.Quiz.StartAsync(_me, 1);
    }

    private string Answer(QuestionState s) => _t.Db.DailyQuestions.Single(q => q.Number == 1 && q.Type == QuestionType.Gat) is var q
        ? HetGat.Parse(QuestionEngine.Parse<CarriereData>(_t.Db.QuizItems.Find(q.QuizItemId)!.Data).Clubs[q.Blanks[0]]).Club
        : "";

    [Theory]
    [InlineData("Southampton (2014–2015, huur)", "Southampton", "2014–2015", true)]
    [InlineData("Fenerbahçe (2026–)", "Fenerbahçe", "2026–", false)]
    [InlineData("Anderlecht (2009)", "Anderlecht", "2009", false)]
    [InlineData("JS Saint-Pierroise (Réunion) (2001–2003)", "JS Saint-Pierroise (Réunion)", "2001–2003", false)]
    [InlineData("Chelsea (2011–2014, eerst op huurbasis)", "Chelsea", "2011–2014", true)]
    [InlineData("Zonder jaren", "Zonder jaren", "", false)]
    public void A_club_line_is_read_as_club_years_and_loan(string line, string club, string years, bool loan) =>
        Assert.Equal(new HetGat.Station(club, years, loan), HetGat.Parse(line));

    [Fact]
    public void The_gap_is_never_the_first_or_last_club_a_loan_or_a_club_that_returns()
    {
        Assert.Equal([1, 3, 4], HetGat.Gaps(Path(0))); // niet Anderlecht, niet de huurbeurt bij Southampton, niet Club Brugge
        var twice = new CarriereData("Lukaku", [], ["Anderlecht (2009–2011)", "Chelsea (2011–2014)", "Everton (2013–2017)", "Chelsea (2021–2024)", "Napoli (2024–)"]);
        Assert.Equal([2], HetGat.Gaps(twice)); // Chelsea komt twee keer: dat gat verraadt zichzelf
        Assert.Empty(HetGat.Gaps(new CarriereData("Kort", [], ["A (2000–2001)", "B (2001–2002)", "C (2002–2003)"])));
    }

    [Fact]
    public void A_known_club_goes_before_an_unknown_one()
    {
        var d = new CarriereData("Mertens", [], ["AA Gent (2005–2007)", "AGOVV Apeldoorn (2007–2009)", "Napoli (2013–2022)", "Galatasaray (2022–2025)"]);
        var counts = new Dictionary<string, int> { [HetGat.Key("Napoli")] = QuestionRules.GatKnownClub, [HetGat.Key("AGOVV Apeldoorn")] = 1 };
        for (var seed = 0; seed < 20; seed++)
            Assert.Equal(2, HetGat.PickGap(d, counts, new Random(seed)));
    }

    [Theory]
    [InlineData("Tottenham Hotspur", "Spurs")]
    [InlineData("Tottenham Hotspur", "tottenham")]
    [InlineData("KRC Genk", "Genk")]
    [InlineData("Standard Luik", "Standard")]
    [InlineData("Standard", "Standard de Liège")]
    [InlineData("Newcastle United", "Newcastle")]
    [InlineData("AC Milan", "Milan")]
    [InlineData("Inter", "Internazionale")]
    [InlineData("Bayern München", "Bayern Munchen")]
    [InlineData("1. FC Köln", "Koln")]
    [InlineData("Schalke 04", "Schalke")]
    [InlineData("Olympique Marseille", "Marseille")]
    [InlineData("Paris Saint-Germain", "PSG")]
    [InlineData("Everton", "Evertn")] // tikfout
    [InlineData("AGOVV Apeldoorn", "AGOVV")] // één opvallend woord
    [InlineData("Hamburger SV", "Hamburger")]
    [InlineData("Atlético Madrid", "Atletico")]
    [InlineData("Sint-Truiden", "STVV")]
    [InlineData("STVV", "Sint-Truiden")]
    [InlineData("Sint-Truidense VV", "stvv")]
    [InlineData("Anderlecht", "RSCA")]
    [InlineData("KV Mechelen", "KVM")]
    [InlineData("KV Oostende", "KVO")]
    [InlineData("KV Kortrijk", "KVK")]
    [InlineData("SV Zulte Waregem", "Essevee")]
    [InlineData("Zulte Waregem", "SVZW")]
    [InlineData("KRC Genk", "Racing Genk")]
    [InlineData("Oud-Heverlee Leuven", "OHL")]
    public void A_club_is_recognised_by_its_usual_names(string club, string guess) =>
        Assert.True(HetGat.IsMatch(guess, club), $"{guess} zou {club} moeten zijn");

    [Theory]
    [InlineData("Manchester United", "Manchester")] // ook City
    [InlineData("Manchester United", "Manchester City")]
    [InlineData("Club Brugge", "Cercle Brugge")]
    [InlineData("Chelsea", "Everton")]
    [InlineData("Real Madrid", "Atlético Madrid")]
    [InlineData("Real Madrid", "Madrid")] // ook Atlético
    [InlineData("Cercle Brugge", "Brugge")] // dat is Club Brugge
    [InlineData("Inter Miami", "Inter")]
    [InlineData("Borussia Dortmund", "Borussia")]
    public void Another_club_is_never_right(string club, string guess) =>
        Assert.False(HetGat.IsMatch(guess, club), $"{guess} is niet {club}");

    [Fact]
    public void The_choices_hold_the_answer_and_three_other_clubs_that_are_not_in_the_path()
    {
        var paths = _db.QuizItems.Select(i => i.Data).ToList().Select(QuestionEngine.Parse<CarriereData>).ToList();
        var d = Path(0);
        for (var seed = 0; seed < 10; seed++)
        {
            var choices = HetGat.PickChoices(d, 3, paths, new Random(seed));
            Assert.Equal(QuestionRules.GatChoices, choices.Count);
            Assert.Contains("Tottenham Hotspur", choices);
            Assert.Equal(choices.Count, choices.Select(HetGat.Key).Distinct().Count());
            var inPath = d.Clubs.Select(c => HetGat.Key(HetGat.Parse(c).Club)).ToHashSet();
            Assert.Single(choices, c => inPath.Contains(HetGat.Key(c)));
        }
    }

    [Fact]
    public async Task The_daily_picks_a_gap_and_choices_once_for_everyone()
    {
        var s = await StartAsync();
        var questions = _db.DailyQuestions.Where(q => q.Type == QuestionType.Gat).ToList();
        Assert.Equal(10, questions.Count);
        Assert.All(questions, q =>
        {
            Assert.Single(q.Blanks);
            Assert.Contains(q.Blanks[0], HetGat.Gaps(QuestionEngine.Parse<CarriereData>(_db.QuizItems.Find(q.QuizItemId)!.Data)));
            Assert.Equal(QuestionRules.GatChoices, q.Choices.Count);
        });

        var gat = s.View!.Gat!;
        Assert.Null(gat.Choices);
        Assert.Single(gat.Stations, st => st.IsGap);
        Assert.Null(gat.Stations.Single(st => st.IsGap).Club);
        Assert.True(gat.Stations[2].Loan);
        Assert.DoesNotContain(Answer(s), System.Text.Json.JsonSerializer.Serialize(s.View));
    }

    [Theory]
    [InlineData(92, 1)]
    [InlineData(30, 1)]
    [InlineData(29, 2)]
    [InlineData(15, 2)]
    [InlineData(8, 3)]
    [InlineData(4, 4)]
    [InlineData(3, 5)]
    [InlineData(1, 5)]
    public void A_club_in_more_career_paths_is_better_known(int paths, int stars) =>
        Assert.Equal(stars, QuestionRules.GatClubStars(paths));

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(1, 2, 2)]
    [InlineData(3, 4, 4)]
    [InlineData(1, 5, 3)]
    [InlineData(5, 1, 3)]
    [InlineData(5, 5, 5)]
    public void A_gap_is_as_hard_as_player_and_club_together(int player, int club, int difficulty) =>
        Assert.Equal(difficulty, QuestionRules.GatDifficulty(player, club));

    [Theory]
    [InlineData(1, "Bekend")]
    [InlineData(3, "Middel")]
    [InlineData(5, "Onbekend")]
    public void The_gap_follows_the_target_difficulty(int target, string club)
    {
        var d = new CarriereData("Proef", [], ["Start (2000–2001)", "Bekend (2001–2002)", "Middel (2002–2003)", "Onbekend (2003–2004)", "Eind (2004–2005)"]);
        var counts = new Dictionary<string, int> { [HetGat.Key("Bekend")] = 50, [HetGat.Key("Middel")] = 10, [HetGat.Key("Onbekend")] = 1 };
        var gap = HetGat.PickGap(d, counts, playerStars: target, target, new Random(1));
        Assert.Equal(club, HetGat.Parse(d.Clubs[gap]).Club);
    }

    [Fact]
    public async Task A_gap_day_goes_from_easy_to_hard_by_player_and_club_together()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Gat)]);
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        var questions = challenge.Questions.OrderBy(q => q.Number).ToList();
        Assert.All(questions, q => Assert.NotNull(q.Difficulty));
        Assert.Equal(questions.Select(q => q.Difficulty), questions.Select(q => q.Difficulty).Order());
    }

    [Fact]
    public async Task A_career_path_uses_the_same_line_without_the_player_until_the_end()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Carriere)]);
        var s = await _t.Quiz.StartAsync(_me, 1);
        var line = s.View!.Gat!;
        Assert.Null(line.Player);
        Assert.Equal(s.View.Step, line.Stations.Count);
        Assert.DoesNotContain(line.Stations, st => st.IsGap);
        Assert.DoesNotContain("Gatspeler", System.Text.Json.JsonSerializer.Serialize(s.View));

        var done = await _t.Quiz.GiveUpAsync(_me, 1);
        Assert.Equal(done.Result!.PlayerName, done.Result.Gat!.Player);
        Assert.Equal(s.View.Steps, done.Result.Gat.Stations.Count);
    }

    [Fact]
    public async Task Typing_the_club_gives_full_speed_points_and_a_wrong_club_costs_five()
    {
        var s = await StartAsync();
        var wrong = await _t.Quiz.GuessAsync(_me, 1, "Real Madrid");
        Assert.Equal(1, wrong.WrongGuesses);
        Assert.Null(wrong.Result);

        var done = await _t.Quiz.GuessAsync(_me, 1, Answer(s));
        Assert.True(done.Result!.Correct);
        Assert.Equal(100 - GameRules.WrongGuessPenalty, done.Result.Points);
        Assert.Equal(Answer(s), done.Result.PlayerName);
        Assert.Equal(Answer(s), done.Result.Gat!.Stations.Single(st => st.IsGap).Club);
    }

    [Fact]
    public async Task The_choices_halve_the_points_once_and_a_wrong_choice_ends_the_question()
    {
        var s = await StartAsync();
        var asked = await _t.Quiz.GuessAsync(_me, 1, QuestionRules.GatAskChoices);
        var choices = asked.View!.Gat!.Choices!;
        Assert.Equal(QuestionRules.GatChoices, choices.Count);
        Assert.Contains(Answer(s), choices);
        Assert.Equal(choices, (await _t.Quiz.GuessAsync(_me, 1, QuestionRules.GatAskChoices)).View!.Gat!.Choices);

        var wrong = await _t.Quiz.GuessAsync(_me, 1, choices.First(c => c != Answer(s)));
        Assert.False(wrong.Result!.Correct);
        Assert.Equal(0, wrong.Result.Points);
        Assert.Equal(choices, wrong.Result.Gat!.Choices);
    }

    [Fact]
    public async Task The_right_choice_gives_half_the_points()
    {
        var s = await StartAsync();
        await _t.Quiz.GuessAsync(_me, 1, QuestionRules.GatAskChoices);
        var done = await _t.Quiz.GuessAsync(_me, 1, Answer(s));
        Assert.True(done.Result!.Correct);
        Assert.Equal(50, done.Result.Points);
    }

    [Theory]
    [InlineData(0, 0, false, 100)]
    [InlineData(0, 2, false, 90)]
    [InlineData(0, 0, true, 50)]
    [InlineData(QuestionRules.GatSeconds + GameRules.LatencyGraceSeconds, 0, false, 50)]
    [InlineData(QuestionRules.GatSeconds + GameRules.LatencyGraceSeconds, 0, true, 25)]
    public void Points_drop_with_time_and_wrong_clubs_and_halve_with_the_choices(double elapsed, int wrong, bool choices, int points) =>
        Assert.Equal(points, QuestionRules.GatPoints(elapsed, wrong, choices));

    [Fact]
    public async Task A_career_path_and_a_gap_about_the_same_player_do_not_meet_in_one_day()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Gat, [QuestionType.Carriere, QuestionType.Gat])]);
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        Assert.Contains(challenge.Questions, q => q.Type == QuestionType.Gat);
        Assert.Contains(challenge.Questions, q => q.Type == QuestionType.Carriere);
        Assert.Equal(challenge.Questions.Count, challenge.Questions.Select(q => q.QuizItemId).Distinct().Count());
    }

    [Fact]
    public async Task A_career_path_and_a_gap_never_share_a_player_even_when_paths_run_short()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Gat, [QuestionType.Carriere, QuestionType.Gat])]);
        // Te weinig paden voor een volledige dag zonder overlap: dan liever een andere dag dan hetzelfde pad twee keer.
        foreach (var item in _db.QuizItems.Where(i => i.Type == QuestionType.Carriere).OrderBy(i => i.Id).Skip(6))
            item.Status = PlayerStatus.Rejected;
        await _db.SaveChangesAsync();

        string Player(DailyQuestion q) => QuestionEngine.Parse<CarriereData>(q.QuizItem!.Data).Answer;
        for (var run = 0; run < 20; run++)
        {
            var questions = await _t.Picker.BuildDailyAsync(_t.Quiz.Today);
            Assert.NotNull(questions);
            var career = questions.Where(q => q.Type == QuestionType.Carriere).Select(Player).ToHashSet();
            Assert.DoesNotContain(questions, q => q.Type == QuestionType.Gat && career.Contains(Player(q)));
        }
    }

    [Fact]
    public async Task Every_real_career_path_with_a_gap_has_choices()
    {
        await new QuestionSeeder(_db, ServerContent.Environment(), NullLogger<QuestionSeeder>.Instance).SeedAsync();
        var paths = _db.QuizItems.Where(i => i.Type == QuestionType.Carriere && i.Status == PlayerStatus.Approved && !i.Key.StartsWith("Gatspeler") && !i.Key.StartsWith("Ander"))
            .Select(i => i.Data).ToList().Select(QuestionEngine.Parse<CarriereData>).ToList();
        Assert.True(paths.Count > 400);
        var counts = HetGat.ClubCounts(paths);
        var rng = new Random(7);
        var withGap = 0;
        foreach (var d in paths)
        {
            var gap = HetGat.PickGap(d, counts, rng);
            if (gap < 0) continue;
            withGap++;
            var choices = HetGat.PickChoices(d, gap, paths, rng);
            Assert.Equal(QuestionRules.GatChoices, choices.Select(HetGat.Key).Distinct().Count());
            Assert.Single(choices, c => HetGat.IsMatch(c, HetGat.Parse(d.Clubs[gap]).Club));
        }
        Assert.True(withGap > 350, $"Maar {withGap} paden met een gat.");
    }

    public void Dispose() => _t.Dispose();
}
