using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>
/// Een vraag van een gespeelde daily achteraf neutraliseren: iedereen die ze speelde, wordt aangevuld tot de volle punten,
/// als VAR-correctie.
/// </summary>
public sealed class HerbeoordelingTests : IDisposable
{
    private const string Reden = "Ook goed";
    private readonly TestDb _t = new();

    public HerbeoordelingTests()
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

    private Herbeoordeling Herbeoordeling => new(_t.Db, _t.Clock, NullLogger<Herbeoordeling>.Instance);
    private static int Max => QuestionTypes.Get(QuestionType.WieBenIk).MaxPoints;

    /// <summary>De daily van vandaag spelen: vraag 1 juist of passen, de rest passen. Geeft de naam van vraag 1 terug.</summary>
    private async Task<string> PlayAsync(string userId, bool eersteJuist = false)
    {
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        foreach (var q in challenge.Questions.OrderBy(q => q.Number))
        {
            await _t.Quiz.StartAsync(userId, q.Number);
            if (q.Number == 1 && eersteJuist) await _t.Quiz.GuessAsync(userId, 1, q.Player!.Name);
            else
            {
                if (q.Number == 1) await _t.Quiz.GuessAsync(userId, 1, "Zwartkop");
                await _t.Quiz.GiveUpAsync(userId, q.Number);
            }
        }
        return challenge.Questions.Single(q => q.Number == 1).Player!.Name;
    }

    private async Task<int> DayPointsAsync(string userId) => (await _t.Quiz.GetOverviewAsync(userId)).TotalPoints;

    [Fact]
    public async Task Everyone_who_played_the_question_is_topped_up_to_full_points()
    {
        var jan = _t.AddUser("jan");
        var piet = _t.AddUser("piet");
        var naam = await PlayAsync(jan);
        await PlayAsync(piet, eersteJuist: true);
        var pietVooraf = await DayPointsAsync(piet);

        await Herbeoordeling.NeutraliseerAsync(_t.Quiz.Today, [naam], Reden);

        // Jan had niets (wat hij typte, telt niet): hij krijgt de volle punten. Piet wordt aangevuld tot het maximum.
        Assert.Equal(Max, await DayPointsAsync(jan));
        Assert.Equal(Max, await DayPointsAsync(piet));
        Assert.True(pietVooraf <= Max);

        var correctie = await _t.Db.ScoreCorrections.SingleAsync(c => c.UserId == jan);
        Assert.Equal(Herbeoordeling.Door, correctie.CreatedBy);
        Assert.Equal(Reden, correctie.Reason);
        Assert.Single((await _t.Corrections.PendingAsync(jan)).Decisions);
    }

    [Fact]
    public async Task Other_questions_are_left_alone()
    {
        var jan = _t.AddUser("jan");
        await PlayAsync(jan);

        Assert.Equal(0, await Herbeoordeling.NeutraliseerAsync(_t.Quiz.Today, ["Iemand anders"], Reden));
        Assert.Empty(await _t.Db.ScoreCorrections.ToListAsync());
    }

    [Fact]
    public async Task A_next_round_only_grants_what_is_new()
    {
        var jan = _t.AddUser("jan");
        var naam = await PlayAsync(jan);

        Assert.Equal(1, await Herbeoordeling.NeutraliseerAsync(_t.Quiz.Today, [naam], Reden));
        Assert.Equal(0, await Herbeoordeling.NeutraliseerAsync(_t.Quiz.Today, [naam], Reden));
        Assert.Equal(Max, await DayPointsAsync(jan));

        // Wie later op de dag speelt, krijgt het bij de volgende ronde; jan niet nog eens.
        var piet = _t.AddUser("piet");
        await PlayAsync(piet);
        Assert.Equal(1, await Herbeoordeling.NeutraliseerAsync(_t.Quiz.Today, [naam], Reden));
        Assert.Equal(Max, await DayPointsAsync(piet));
        Assert.Equal(Max, await DayPointsAsync(jan));
        Assert.Equal(2, await _t.Db.ScoreCorrections.CountAsync());
    }

    [Fact]
    public async Task A_day_of_an_earlier_month_is_left_alone()
    {
        var jan = _t.AddUser("jan");
        var naam = await PlayAsync(jan);

        _t.Clock.Advance(TimeSpan.FromDays(40));
        Assert.Equal(0, await Herbeoordeling.NeutraliseerAsync(_t.Quiz.Today.AddDays(-40), [naam], Reden));
    }
}
