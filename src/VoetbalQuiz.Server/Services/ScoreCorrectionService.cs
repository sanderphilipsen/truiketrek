using Microsoft.EntityFrameworkCore;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// VAR-correcties (zie <see cref="ScoreCorrectionRules"/>): de admin kent een speler punten toe op de daily van een dag,
/// de speler ziet ze bij zijn volgende bezoek in de VAR-popup op Home. De punten zelf tellen mee via
/// <see cref="ResultsService"/> (dagklassement, dagwinnaar zolang de dag nog niet afgesloten is, XP) en
/// <see cref="MonthRankingService"/> (maandklassement).
/// </summary>
public class ScoreCorrectionService(QuizDbContext db, TimeProvider clock, ResultsService results)
{
    private DateOnly Today => QuizClock.Today(clock);
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    // ---------- Admin ----------

    public async Task<AdminScoreCorrection> GrantAsync(ScoreCorrectionRequest req, string adminName)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.UserName == (req.UserName ?? "").Trim() && u.DeletedAt == null)
                   ?? throw new QuizException("Er bestaat geen speler met die naam.");
        if (req.Points < 1)
            throw new QuizException("Geef minstens 1 punt.");
        if (!ScoreCorrectionRules.AllowedDay(req.Date, Today))
            throw new QuizException(req.Date > Today
                ? "Een dag in de toekomst kan je niet corrigeren."
                : "Enkel een dag van deze maand: een afgesloten maand verschuift niet meer.");
        var reason = string.IsNullOrWhiteSpace(req.Reason) ? null : req.Reason.Trim();
        if (reason?.Length > ScoreCorrectionRules.MaxReasonLength)
            throw new QuizException($"Hou de reden onder {ScoreCorrectionRules.MaxReasonLength} tekens.");

        var challengeId = await db.DailyChallenges
                              .Where(c => c.SpecialEventId == null && c.Date == req.Date)
                              .Select(c => (int?)c.Id)
                              .FirstOrDefaultAsync()
                          ?? throw new QuizException("Op die dag was er geen daily.");

        var granted = ScoreCorrectionRules.Granted(req.Points, await DayPointsAsync(user.Id, challengeId));
        if (granted == 0)
            throw new QuizException($"{user.UserName} heeft op die dag al het maximum van {QuestionTypes.DayMaxPoints} punten.");

        var correction = new ScoreCorrection
        {
            UserId = user.Id,
            DailyChallengeId = challengeId,
            Points = granted,
            Reason = reason,
            CreatedBy = adminName,
            CreatedAt = Now,
        };
        db.ScoreCorrections.Add(correction);
        await db.SaveChangesAsync();
        results.ForgetUserCards(); // het level kan veranderd zijn
        return ToAdmin(correction, req.Date);
    }

    /// <summary>De correcties van een speler, de nieuwste eerst; null als die speler niet bestaat.</summary>
    public async Task<List<AdminScoreCorrection>?> ListAsync(string userName)
    {
        var userId = await db.Users.Where(u => u.UserName == userName.Trim()).Select(u => u.Id).FirstOrDefaultAsync();
        if (userId is null) return null;
        return (await db.ScoreCorrections
                .Where(c => c.UserId == userId)
                .Select(c => new { Correction = c, c.DailyChallenge.Date })
                .ToListAsync())
            .OrderByDescending(c => c.Correction.CreatedAt).ThenByDescending(c => c.Correction.Id)
            .Select(c => ToAdmin(c.Correction, c.Date))
            .ToList();
    }

    /// <summary>Een correctie intrekken kan zolang de speler de popup nog niet zag; daarna zou hij punten zien verdwijnen.</summary>
    public async Task RevokeAsync(int id)
    {
        var correction = await db.ScoreCorrections.FindAsync(id) ?? throw new QuizException("Die correctie bestaat niet.");
        if (correction.SeenAt is not null)
            throw new QuizException("De speler zag deze correctie al; intrekken kan niet meer.");
        db.ScoreCorrections.Remove(correction);
        await db.SaveChangesAsync();
        results.ForgetUserCards();
    }

    private static AdminScoreCorrection ToAdmin(ScoreCorrection c, DateOnly date) =>
        new(c.Id, date, c.Points, c.Reason, c.CreatedBy, c.CreatedAt, c.SeenAt);

    // ---------- Speler ----------

    /// <summary>De correcties die de speler nog niet zag, de oudste dag eerst. Leeg = geen VAR-popup.</summary>
    public async Task<VarReview> PendingAsync(string userId)
    {
        var pending = await db.ScoreCorrections
            .Where(c => c.UserId == userId && c.SeenAt == null)
            .Select(c => new { c.Id, c.DailyChallengeId, c.DailyChallenge.Date, c.Points, c.Reason })
            .ToListAsync();
        var decisions = new List<VarDecision>();
        foreach (var c in pending.OrderBy(c => c.Date).ThenBy(c => c.Id))
            decisions.Add(new VarDecision(c.Id, c.Date, c.Points, c.Reason, await DayPointsAsync(userId, c.DailyChallengeId)));
        return new VarReview(decisions);
    }

    /// <summary>De speler klikte de popup weg. Enkel zijn eigen correcties; al geziene blijven op hun eerste moment.</summary>
    public async Task MarkSeenAsync(string userId, IEnumerable<int> ids)
    {
        var list = ids.Distinct().ToList();
        var seen = await db.ScoreCorrections
            .Where(c => c.UserId == userId && c.SeenAt == null && list.Contains(c.Id))
            .ToListAsync();
        if (seen.Count == 0) return;
        foreach (var c in seen) c.SeenAt = Now;
        await db.SaveChangesAsync();
    }

    /// <summary>Je score op een daily, met de correcties erbij en nooit boven het maximum van een dag.</summary>
    private async Task<int> DayPointsAsync(string userId, int challengeId)
    {
        var played = await db.Attempts
            .Where(a => a.UserId == userId && a.AnsweredAt != null && a.DailyQuestion.DailyChallengeId == challengeId)
            .SumAsync(a => a.Points);
        var corrected = await db.ScoreCorrections
            .Where(c => c.UserId == userId && c.DailyChallengeId == challengeId)
            .SumAsync(c => c.Points);
        return corrected > 0 ? Math.Min(played + corrected, QuestionTypes.DayMaxPoints) : played;
    }
}
