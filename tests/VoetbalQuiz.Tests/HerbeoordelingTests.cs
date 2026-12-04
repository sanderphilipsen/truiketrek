using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>
/// Herbeoordeling van een gespeelde daily: een gok die toen fout gerekend werd en nu aanvaard wordt (bv. een nieuwe alias),
/// levert alsnog punten op als VAR-correctie.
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

    /// <summary>Vraag 1: eerst "Zwartkop" (fout), dan opgeven. De rest passen.</summary>
    private async Task<DailyQuestion> PlayAsync(string userId, string gok = "Zwartkop")
    {
        var challenge = await _t.Quiz.GetOrCreateChallengeAsync(_t.Quiz.Today);
        foreach (var q in challenge.Questions.OrderBy(q => q.Number))
        {
            await _t.Quiz.StartAsync(userId, q.Number);
            if (q.Number == 1) await _t.Quiz.GuessAsync(userId, 1, gok);
            await _t.Quiz.GiveUpAsync(userId, q.Number);
        }
        return challenge.Questions.Single(q => q.Number == 1);
    }

    [Fact]
    public async Task A_guess_that_is_now_accepted_earns_the_points_as_var_correction()
    {
        var jan = _t.AddUser("jan");
        var vraag = await PlayAsync(jan);
        Assert.Equal(0, (await _t.Quiz.GetOverviewAsync(jan)).TotalPoints);

        // Zoals de nieuwe alias "Eto": de gok van toen is nu een geldig antwoord.
        vraag.Player!.Answers = [.. vraag.Player.Answers, "Zwartkop"];
        await _t.Db.SaveChangesAsync();

        Assert.Equal(1, await Herbeoordeling.RunAsync(_t.Quiz.Today, Reden));

        var correctie = await _t.Db.ScoreCorrections.SingleAsync();
        Assert.Equal(jan, correctie.UserId);
        Assert.Equal(Herbeoordeling.Door, correctie.CreatedBy);
        Assert.Equal(Reden, correctie.Reason);
        Assert.True(correctie.Points > 0);
        Assert.Equal(correctie.Points, (await _t.Quiz.GetOverviewAsync(jan)).TotalPoints);
        Assert.Single((await _t.Corrections.PendingAsync(jan)).Decisions);
    }

    [Fact]
    public async Task Runs_only_once()
    {
        var jan = _t.AddUser("jan");
        var vraag = await PlayAsync(jan);
        vraag.Player!.Answers = [.. vraag.Player.Answers, "Zwartkop"];
        await _t.Db.SaveChangesAsync();

        Assert.Equal(1, await Herbeoordeling.RunAsync(_t.Quiz.Today, Reden));
        Assert.Equal(0, await Herbeoordeling.RunAsync(_t.Quiz.Today, Reden));
        Assert.Equal(1, await _t.Db.ScoreCorrections.CountAsync());
    }

    [Fact]
    public async Task A_guess_that_is_still_wrong_earns_nothing()
    {
        var jan = _t.AddUser("jan");
        await PlayAsync(jan);

        Assert.Equal(0, await Herbeoordeling.RunAsync(_t.Quiz.Today, Reden));
        Assert.Empty(await _t.Db.ScoreCorrections.ToListAsync());
    }

    [Fact]
    public async Task A_day_of_an_earlier_month_is_left_alone()
    {
        var jan = _t.AddUser("jan");
        var vraag = await PlayAsync(jan);
        vraag.Player!.Answers = [.. vraag.Player.Answers, "Zwartkop"];
        await _t.Db.SaveChangesAsync();

        _t.Clock.Advance(TimeSpan.FromDays(40));
        Assert.Equal(0, await Herbeoordeling.RunAsync(_t.Quiz.Today.AddDays(-40), Reden));
    }
}
