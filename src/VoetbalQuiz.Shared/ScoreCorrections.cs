namespace VoetbalQuiz.Shared;

/// <summary>
/// VAR-correctie: een admin kent een speler achteraf punten toe op de daily van een dag (bv. na een bug). De punten tellen
/// mee in de dagscore, het maandklassement en XP, nooit boven <see cref="QuestionTypes.DayMaxPoints"/> per dag. Een dag die
/// al afgesloten was, houdt zijn dagwinnaar en podium. De speler ziet de correctie bij zijn volgende bezoek in een VAR-popup.
/// </summary>
public static class ScoreCorrectionRules
{
    public const int DefaultPoints = 75;
    public const int MaxReasonLength = 140;

    /// <summary>
    /// Enkel een dag van de lopende maand, tot en met vandaag: een afgesloten maand (Gouden Bal) verschuift niet meer.
    /// </summary>
    public static bool AllowedDay(DateOnly date, DateOnly today) =>
        date <= today && date.Year == today.Year && date.Month == today.Month;

    /// <summary>Wat er werkelijk bijkomt: hoogstens wat de dag nog tot <see cref="QuestionTypes.DayMaxPoints"/> kan.</summary>
    public static int Granted(int requested, int dayPointsSoFar) =>
        Math.Clamp(Math.Min(requested, QuestionTypes.DayMaxPoints - dayPointsSoFar), 0, QuestionTypes.DayMaxPoints);
}

/// <summary>Een admin kent <paramref name="Points"/> punten toe aan een speler op de daily van <paramref name="Date"/>.</summary>
public record ScoreCorrectionRequest(string UserName, DateOnly Date, int Points, string? Reason);

/// <summary>Een correctie zoals de admin ze ziet. SeenAt: wanneer de speler de VAR-popup wegklikte (null = nog niet).</summary>
public record AdminScoreCorrection(int Id, DateOnly Date, int Points, string? Reason, string CreatedBy, DateTime CreatedAt, DateTime? SeenAt);

/// <summary>Eén herziene beslissing in de VAR-popup. DayPoints: je dagscore van die dag, met de correctie erbij.</summary>
public record VarDecision(int Id, DateOnly Date, int Points, string? Reason, int DayPoints);

/// <summary>De correcties die de speler nog niet zag; leeg = geen popup.</summary>
public record VarReview(List<VarDecision> Decisions)
{
    public int Total => Decisions.Sum(d => d.Points);
}

/// <summary>De speler klikte de VAR-popup weg voor deze correcties.</summary>
public record VarSeenRequest(List<int> Ids);
