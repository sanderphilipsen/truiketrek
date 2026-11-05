using Microsoft.Extensions.Time.Testing;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>De Groepschat (backlog 050): de klok per bericht, de punten, wat de speler ziet en de controles op een chat.</summary>
public sealed class GroepschatTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly FakeTimeProvider _clock;
    private readonly QuizService _quiz;
    private readonly string _me;

    private static GroepschatData Chat(int i = 0) => new($"⚽ De mannen {i} 🏆", $"Ploeg {i}", [$"Bijnaam{i}"], $"Seizoen {i}", $"🏆 Ploeg {i} – Seizoen {i}",
    [
        new("Kitman", null, null, "Valiezen klaar? Neem genoeg sokken mee 🧦", "Feit 1"),
        new("De Lange", "Lange Speler", QuestionRules.GroepschatVerzonnen, "Weer een clean sheet 🧤", "Feit 2"),
        new("Trainer", null, null, "0-2 achter en toch gewonnen 😅", "Feit 3"),
        new("De Lange", "Lange Speler", QuestionRules.GroepschatVerzonnen, "Kazan, ik zal je nooit vergeten 🙏", "Feit 4"),
        new("Vince", "Vincent Kompany", QuestionRules.GroepschatEcht, "De bronzen medaille pakken we nog 🥉", "Feit 5"),
        new("Rom", "Romelu Lukaku", QuestionRules.GroepschatEcht, "Derde van de wereld 🌍", "Feit 6"),
    ]);

    public GroepschatTests()
    {
        _clock = _t.Clock;
        for (var i = 0; i < 12; i++)
        {
            var json = QuestionEngine.Serialize(Chat(i));
            _t.Db.QuizItems.Add(new QuizItem
            {
                Type = QuestionType.Groepschat, Key = QuestionEngine.KeyFor(QuestionType.Groepschat, json), Data = json, Status = PlayerStatus.Review,
            });
        }
        var user = new AppUser { UserName = "sander" };
        _t.Db.Users.Add(user);
        _t.Db.SaveChanges();
        _me = user.Id;
        _quiz = _t.Quiz;
    }

    public void Dispose() => _t.Dispose();

    [Fact]
    public void Six_messages_six_seconds_apart_then_ten_seconds_and_ten_points_less_per_message()
    {
        Assert.True(QuestionRules.Reveals(QuestionType.Groepschat));
        Assert.Equal(QuestionRules.GroepschatStepSeconds, QuestionRules.StepSeconds(QuestionType.Groepschat));
        var q = new TestQuestion(new QuizItem { Type = QuestionType.Groepschat, Key = "k", Data = QuestionEngine.Serialize(Chat()) });
        Assert.Equal(6 * 6 + 10, QuestionEngine.TimeLimit(q));

        int Points(double elapsed, int wrong = 0) =>
            QuestionRules.RevealPointsAt(elapsed, QuestionRules.GroepschatMessages, wrong, QuestionRules.GroepschatStepSeconds);
        Assert.Equal(100, Points(0));
        Assert.Equal(90, Points(QuestionRules.GroepschatStepSeconds + GameRules.LatencyGraceSeconds + 0.1));
        Assert.Equal(50, Points(45)); // bericht 6, de laatste seconden
        Assert.Equal(50 - GameRules.WrongGuessPenalty, Points(45, 1));
    }

    [Fact]
    public void While_playing_only_released_messages_without_facts_or_who_and_afterwards_everything()
    {
        var d = Chat();
        var playing = Groepschatten.View(d, 2, reveal: false);
        Assert.Equal(2, playing.Messages.Count);
        Assert.All(playing.Messages, m => { Assert.Null(m.Fact); Assert.Null(m.Who); });
        Assert.Null(playing.Reveal);

        var after = Groepschatten.View(d, 0, reveal: true);
        Assert.Equal(6, after.Messages.Count);
        Assert.Equal(d.Reveal, after.Reveal);
        Assert.Equal("Lange Speler", after.Messages[1].Who);
        Assert.Null(after.Messages[0].Who); // een rol
        Assert.Equal("Feit 6", after.Messages[5].Fact);
        // Dezelfde afzender, dezelfde kleur; een andere afzender, een andere kleur.
        Assert.Equal(after.Messages[1].Color, after.Messages[3].Color);
        Assert.NotEqual(after.Messages[0].Color, after.Messages[1].Color);
    }

    [Fact]
    public void The_editor_refuses_a_wrong_count_an_early_real_nickname_a_leak_and_a_long_text()
    {
        List<string> Problems(GroepschatData d) => QuestionEngine.Problems(QuestionType.Groepschat, QuestionEngine.Serialize(d));
        var good = Chat();
        Assert.Empty(Problems(good));

        Assert.NotEmpty(Problems(good with { Messages = good.Messages.Take(5).ToList() }));
        // Een echte bijnaam in bericht 2 verraadt te veel.
        Assert.NotEmpty(Problems(good with { Messages = [good.Messages[0], good.Messages[4], .. good.Messages.Skip(2)] }));
        // Een bijnaam zonder wie erachter zit, en een rol met iemand erachter.
        Assert.NotEmpty(Problems(good with { Messages = [good.Messages[0], good.Messages[1] with { Who = null }, .. good.Messages.Skip(2)] }));
        Assert.NotEmpty(Problems(good with { Messages = [good.Messages[0] with { Who = "Iemand" }, .. good.Messages.Skip(1)] }));
        // De ploeg of een alias in een bericht of in de groepsnaam (ook met andere hoofdletters of accenten).
        Assert.NotEmpty(Problems(good with { Messages = [good.Messages[0] with { Text = "Leve PLOEG 0!" }, .. good.Messages.Skip(1)] }));
        Assert.NotEmpty(Problems(good with { Group = "Bijnaam0 forever" }));
        Assert.NotEmpty(Problems(good with { Messages = [good.Messages[0] with { Sender = "Ploeg 0-fotograaf" }, .. good.Messages.Skip(1)] }));
        Assert.NotEmpty(Problems(good with { Messages = [good.Messages[0] with { Text = new string('a', QuestionRules.GroepschatMaxText + 1) }, .. good.Messages.Skip(1)] }));
        Assert.NotEmpty(Problems(good with { Messages = [good.Messages[0] with { Fact = "" }, .. good.Messages.Skip(1)] }));
    }

    [Fact]
    public void A_reply_quotes_an_earlier_message_and_reactions_are_only_emoji()
    {
        var good = Chat();
        var msgs = good.Messages.ToList();
        msgs[2] = msgs[2] with { ReplyTo = 1, Reactions = new() { ["😂"] = 3, ["👍"] = 1 } };
        var chat = good with { Messages = msgs };
        List<string> Problems(GroepschatData d) => QuestionEngine.Problems(QuestionType.Groepschat, QuestionEngine.Serialize(d));
        Assert.Empty(Problems(chat));

        var view = Groepschatten.View(chat, 3, reveal: false);
        Assert.Equal("Kitman", view.Messages[2].Reply!.Sender);
        Assert.Equal(view.Messages[0].Color, view.Messages[2].Reply!.Color);
        Assert.Equal([new ChatReactie("😂", 3), new ChatReactie("👍", 1)], view.Messages[2].Reactions);
        Assert.True(ChatWeergave.Quote(new string('x', 30) + " " + new string('y', 40)).Length <= QuestionRules.GroepschatQuoteLength + 1);

        // Een antwoord op een later bericht (of zichzelf), en een reactie met letters, mogen niet.
        msgs[2] = msgs[2] with { ReplyTo = 3, Reactions = null };
        Assert.NotEmpty(Problems(good with { Messages = msgs }));
        msgs[2] = msgs[2] with { ReplyTo = null, Reactions = new() { ["haha"] = 2 } };
        Assert.NotEmpty(Problems(good with { Messages = msgs }));
        // Een echte bijnaam als @vermelding vóór bericht 5 verraadt evenveel.
        msgs[2] = msgs[2] with { Reactions = null, Text = "Goed gedaan @Rom" };
        Assert.NotEmpty(Problems(good with { Messages = msgs }));
    }

    [Fact]
    public async Task The_daily_releases_a_message_every_few_seconds_and_reveals_the_team_afterwards()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Groepschat)]);
        var question = (await _quiz.GetOrCreateChallengeAsync(_quiz.Today)).Questions.Single(q => q.Number == 1);
        var data = QuestionEngine.Parse<GroepschatData>(question.QuizItem!.Data);

        var start = await _quiz.StartAsync(_me, 1);
        Assert.Single(start.View!.Chat!.Messages);
        Assert.Equal(QuestionRules.GroepschatNotice, start.View.Note);
        Assert.Null(start.Result);

        _clock.Advance(TimeSpan.FromSeconds(2 * QuestionRules.GroepschatStepSeconds + 1));
        var later = await _quiz.GetStateAsync(_me, 1);
        Assert.Equal(3, later.View!.Chat!.Messages.Count);
        Assert.Equal(3, later.View.Step);

        var wrong = await _quiz.GuessAsync(_me, 1, "Een andere ploeg");
        Assert.Null(wrong.Result);
        var done = await _quiz.GuessAsync(_me, 1, data.Aliases[0]);
        Assert.True(done.Result!.Correct);
        Assert.Equal(80 - GameRules.WrongGuessPenalty, done.Result.Points);
        Assert.Equal(data.Reveal, done.Result.Chat!.Reveal);
        Assert.All(done.Result.Chat.Messages, m => Assert.NotNull(m.Fact));
    }

    [Fact]
    public async Task The_same_team_never_twice_in_one_daily()
    {
        // Twee seizoenen van dezelfde ploeg: hoogstens één ervan per reeks.
        foreach (var item in _t.Db.QuizItems.Where(i => i.Type == QuestionType.Groepschat).OrderBy(i => i.Id).Take(2).ToList())
        {
            var d = QuestionEngine.Parse<GroepschatData>(item.Data);
            item.Data = QuestionEngine.Serialize(d with { Answer = "Club Brugge", Aliases = ["Club"] });
        }
        _t.Db.SaveChanges();
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.Groepschat)]);
        var challenge = await _quiz.GetOrCreateChallengeAsync(_quiz.Today);
        Assert.True(challenge.Questions.Count(q => QuestionEngine.Parse<GroepschatData>(q.QuizItem!.Data).Answer == "Club Brugge") <= 1);
    }

    private sealed record TestQuestion(QuizItem QuizItem) : IQuizQuestion
    {
        public int Id => 1;
        public int Number => 1;
        public QuestionType Type => QuestionType.Groepschat;
        public Player? Player => null;
        public List<int> Blanks { get; } = [];
        public List<string> Choices { get; } = [];
        public List<Player> CounterPlayers { get; } = [];
        public int Part => 0;
    }
}
