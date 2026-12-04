using Microsoft.EntityFrameworkCore;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Herbeoordeelt een gespeelde daily nadat de antwoordcontrole verbeterd is (nieuwe alias, betere achternaam): bij elke
/// poging die niet (volledig) juist was, wordt de laatste gok opnieuw beoordeeld met de huidige regels. Wat nu meer
/// punten oplevert, komt erbij als VAR-correctie (<see cref="ScoreCorrection"/>), met de VAR-popup voor de speler.
/// <para>
/// Enkel de laatste gok wordt bewaard (<see cref="AttemptState.LastGuess"/>): wie daarna nog iets anders typte, valt
/// erbuiten. De tijd is die van het einde van de vraag (opgeven of tijd om), dus nooit meer punten dan toen mogelijk.
/// Draait één keer per dag en reden: een tweede keer (volgende herstart) doet niets.
/// </para>
/// </summary>
public class Herbeoordeling(QuizDbContext db, TimeProvider clock, ILogger<Herbeoordeling> logger)
{
    public const string Door = "Herbeoordeling";

    /// <summary>Types waar de laatste gok een getypte naam is; andere types worden niet herbeoordeeld.</summary>
    private static readonly HashSet<QuestionType> Getypt =
    [
        QuestionType.WieBenIk, QuestionType.Carriere, QuestionType.Emoji, QuestionType.Wissel, QuestionType.Rugnummer,
        QuestionType.Mannetje, QuestionType.CloseUp, QuestionType.Opstelling, QuestionType.Lijst,
    ];

    /// <summary>Herbeoordeelt de gewone daily van <paramref name="date"/>. Geeft het aantal toegekende correcties terug.</summary>
    public async Task<int> RunAsync(DateOnly date, string reason)
    {
        if (!ScoreCorrectionRules.AllowedDay(date, QuizClock.Today(clock))) return 0;

        var challenge = await db.DailyChallenges
            .Include(c => c.Questions).ThenInclude(q => q.Player)
            .Include(c => c.Questions).ThenInclude(q => q.QuizItem)
            .FirstOrDefaultAsync(c => c.SpecialEventId == null && c.Date == date);
        if (challenge is null) return 0;
        if (await db.ScoreCorrections.AnyAsync(c => c.DailyChallengeId == challenge.Id && c.CreatedBy == Door && c.Reason == reason))
            return 0;

        var questions = challenge.Questions.Where(q => Getypt.Contains(q.Type)).ToDictionary(q => q.Id);
        var ids = questions.Keys.ToList();
        var attempts = await db.Attempts.AsNoTracking()
            .Where(a => ids.Contains(a.DailyQuestionId) && a.AnsweredAt != null && !a.Correct && a.LastGuess != null)
            .ToListAsync();

        var extra = new Dictionary<string, int>();
        foreach (var a in attempts)
        {
            var winst = Winst(questions[a.DailyQuestionId], a);
            if (winst > 0) extra[a.UserId] = extra.GetValueOrDefault(a.UserId) + winst;
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var granted = 0;
        foreach (var (userId, points) in extra)
        {
            var played = await db.Attempts
                .Where(a => a.UserId == userId && a.AnsweredAt != null && a.DailyQuestion.DailyChallengeId == challenge.Id)
                .SumAsync(a => a.Points);
            var corrected = await db.ScoreCorrections
                .Where(c => c.UserId == userId && c.DailyChallengeId == challenge.Id)
                .SumAsync(c => c.Points);
            var toegekend = ScoreCorrectionRules.Granted(points, played + corrected);
            if (toegekend == 0) continue;
            db.ScoreCorrections.Add(new ScoreCorrection
            {
                UserId = userId,
                DailyChallengeId = challenge.Id,
                Points = toegekend,
                Reason = reason,
                CreatedBy = Door,
                CreatedAt = now,
            });
            granted++;
        }
        await db.SaveChangesAsync();
        logger.LogInformation("Herbeoordeling daily {Date}: {Attempts} foute pogingen bekeken, {Granted} spelers kregen punten bij",
            date, attempts.Count, granted);
        return granted;
    }

    /// <summary>Hoeveel punten de laatste gok met de huidige regels méér oplevert (0 als hij nog altijd fout is).</summary>
    public static int Winst(DailyQuestion question, Attempt original)
    {
        if (string.IsNullOrWhiteSpace(original.LastGuess) || original.AnsweredAt is null) return 0;

        // De toestand vlak vóór die laatste gok: die gok telde toen als fout.
        var lijst = question.Type is QuestionType.Opstelling or QuestionType.Lijst;
        var vooraf = new Attempt
        {
            UserId = original.UserId,
            DailyQuestionId = original.DailyQuestionId,
            StartedAt = original.StartedAt,
            WrongGuesses = lijst ? original.WrongGuesses : Math.Max(0, original.WrongGuesses - 1),
            Guesses = Math.Max(0, original.Guesses - 1),
            Found = [.. original.Found],
            Skipped = [.. original.Skipped],
            Choice = original.Choice,
        };
        var elapsed = Math.Min(AttemptFlow.Seconds(original.StartedAt, original.AnsweredAt.Value), QuestionEngine.TimeLimit(question));

        var outcome = QuestionEngine.Guess(question, vooraf, original.LastGuess.Trim(), elapsed);
        int nieuw;
        if (lijst)
        {
            if (vooraf.Found.Count <= original.Found.Count) return 0;
            nieuw = outcome.Done ? outcome.Points : QuestionEngine.PointsWhenStopped(question, vooraf);
        }
        else
        {
            if (!outcome.Correct) return 0;
            nieuw = outcome.Points;
        }
        return Math.Max(0, nieuw - original.Points);
    }
}
