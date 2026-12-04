using Microsoft.EntityFrameworkCore;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Neutraliseert een vraag van een gespeelde daily achteraf (bv. een geldig antwoord werd fout gerekend): iedereen die
/// de vraag speelde, wordt aangevuld tot de volle punten van die vraag, met een VAR-correctie (<see cref="ScoreCorrection"/>)
/// en de VAR-popup. Wat iemand toen typte, doet er niet toe: enkel de laatste gok wordt bewaard.
/// <para>
/// Bij een opstelling of een lijst gaat het enkel om de plaats van die speler: wie die niet vond, krijgt de punten van
/// die ene plaats erbij. Mag herhaald worden: per speler komt enkel bij wat nog niet toegekend was (zie
/// <see cref="HerbeoordelingRunner"/>, dat het blijft doen zolang de dag loopt).
/// </para>
/// </summary>
public class Herbeoordeling(QuizDbContext db, TimeProvider clock, ILogger<Herbeoordeling> logger)
{
    public const string Door = "Herbeoordeling";

    /// <summary>
    /// Neutraliseert op de gewone daily van <paramref name="date"/> de vragen over <paramref name="names"/>.
    /// Geeft het aantal spelers terug dat punten bijkreeg.
    /// </summary>
    public async Task<int> NeutraliseerAsync(DateOnly date, IReadOnlyCollection<string> names, string reason)
    {
        if (!ScoreCorrectionRules.AllowedDay(date, QuizClock.Today(clock))) return 0;

        var challenge = await db.DailyChallenges
            .Include(c => c.Questions).ThenInclude(q => q.Player)
            .Include(c => c.Questions).ThenInclude(q => q.QuizItem)
            .FirstOrDefaultAsync(c => c.SpecialEventId == null && c.Date == date);
        if (challenge is null) return 0;
        // Wat elke speler voor deze reden al kreeg: een volgende ronde kent enkel het verschil toe (bv. wie intussen speelde).
        var al = await db.ScoreCorrections
            .Where(c => c.DailyChallengeId == challenge.Id && c.CreatedBy == Door && c.Reason == reason)
            .GroupBy(c => c.UserId)
            .Select(g => new { UserId = g.Key, Points = g.Sum(c => c.Points) })
            .ToDictionaryAsync(x => x.UserId, x => x.Points);

        var wanted = names.Select(AnswerMatcher.Normalize).ToHashSet();
        var questions = challenge.Questions.Where(q => Concerns(q, wanted)).ToDictionary(q => q.Id);
        var ids = questions.Keys.ToList();
        var attempts = await db.Attempts.AsNoTracking()
            .Where(a => ids.Contains(a.DailyQuestionId) && a.AnsweredAt != null)
            .ToListAsync();

        var extra = new Dictionary<string, int>();
        foreach (var a in attempts)
        {
            var winst = Winst(questions[a.DailyQuestionId], a, wanted);
            if (winst > 0) extra[a.UserId] = extra.GetValueOrDefault(a.UserId) + winst;
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var granted = 0;
        foreach (var (userId, owed) in extra)
        {
            var points = owed - al.GetValueOrDefault(userId);
            if (points <= 0) continue;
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
        logger.LogInformation("Herbeoordeling daily {Date}: {Questions} vragen geneutraliseerd, {Attempts} pogingen, {Granted} spelers kregen punten bij",
            date, questions.Count, attempts.Count, granted);
        return granted;
    }

    /// <summary>Gaat de vraag over een van de namen: als antwoord, of als open plaats in een opstelling of lijst.</summary>
    private static bool Concerns(DailyQuestion q, HashSet<string> wanted) => q.Type switch
    {
        QuestionType.Opstelling => OpenSlots(q, wanted).Count > 0,
        QuestionType.Lijst => OpenSlots(q, wanted).Count > 0,
        _ => QuestionEngine.AnswerLabel(q) is { Length: > 0 } label && wanted.Contains(AnswerMatcher.Normalize(label)),
    };

    /// <summary>Opstelling: de open plaatsen (index) van die spelers. Lijst: hun plaats in de lijst.</summary>
    private static List<int> OpenSlots(DailyQuestion q, HashSet<string> wanted) => q.Type switch
    {
        QuestionType.Opstelling => QuestionEngine.Data<OpstellingData>(q) is var d
            ? q.Blanks.Where(i => i < d.Players.Count && wanted.Contains(AnswerMatcher.Normalize(d.Players[i].Name))).ToList()
            : [],
        QuestionType.Lijst => QuestionEngine.Data<LijstData>(q) is var l
            ? Enumerable.Range(0, l.Names.Count).Where(i => wanted.Contains(AnswerMatcher.Normalize(l.Names[i].Name))).ToList()
            : [],
        _ => [],
    };

    /// <summary>Hoeveel punten erbij komen om die vraag (of die plaats) te neutraliseren.</summary>
    public static int Winst(DailyQuestion q, Attempt a, HashSet<string> wanted)
    {
        int vol;
        switch (q.Type)
        {
            case QuestionType.Opstelling:
            {
                var gemist = OpenSlots(q, wanted).Count(i => !a.Found.Contains(i));
                vol = QuestionRules.OpstellingPoints(Math.Min(a.Found.Count + gemist, q.Blanks.Count), q.Blanks.Count);
                break;
            }
            case QuestionType.Lijst:
            {
                var names = QuestionEngine.Data<LijstData>(q).Names.Count;
                var gemist = OpenSlots(q, wanted).Count(i => !a.Found.Contains(i));
                vol = QuestionRules.LijstPoints(Math.Min(a.Found.Count + gemist, names), names);
                break;
            }
            default:
                vol = QuestionTypes.Get(q.Type).MaxPoints;
                break;
        }
        return Math.Max(0, vol - a.Points);
    }
}
