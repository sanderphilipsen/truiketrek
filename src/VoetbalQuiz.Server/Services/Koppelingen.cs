using System.Globalization;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Koppelen: een thema (<see cref="KoppelenData"/>) met een pool van paren, waaruit de server per vraag
/// <see cref="QuestionRules.KoppelenPairs"/> paren trekt. Hier staat wat het type eigen is: samenstellen, de controles,
/// de punten en wat de speler te zien krijgt.
///
/// De set ligt vast in de vraag zelf (<see cref="IQuizQuestion.Choices"/>), zoals bij De Weegschaal: zo krijgt iedereen
/// dezelfde kaartjes in dezelfde volgorde, en blijft een gespeelde vraag kloppen als het thema later bijgewerkt wordt.
/// Eerst de rechterkolom ("R|tekst") in de volgorde op het scherm, dan de linkerkolom ("L|index rechts|tekst|regeltje"),
/// ook in de volgorde op het scherm. De koppeling (de index rechts) gaat nooit naar de client vóór het antwoord.
///
/// De poging: <see cref="AttemptState.Found"/> houdt per kaartje links de gekozen index rechts bij
/// (<see cref="QuestionRules.KoppelenNone"/> = los), <see cref="AttemptState.Skipped"/> het moment van insturen (tienden van seconden).
/// </summary>
public static class Koppelingen
{
    private const char Sep = '|';
    private const string RightTag = "R", LeftTag = "L";

    /// <summary>Een getrokken set: de kolommen in de volgorde op het scherm en per kaartje links de juiste index rechts.</summary>
    public record Set(List<KoppelenKaart> Left, List<KoppelenKaart> Right, List<int> Answer);

    // ---------- Samenstellen ----------

    /// <summary>
    /// Trekt <see cref="QuestionRules.KoppelenPairs"/> paren met precies één oplossing: elk kaartje links en elk kaartje
    /// rechts komt één keer voor, geen kaartje rechts verraadt zijn partner (<see cref="Leaks"/>), en bij een thema met
    /// getallen liggen die minstens <see cref="KoppelenData.MinGap"/> uit elkaar. Lukt dat niet na een paar pogingen, dan
    /// zonder de afstand tussen de getallen; de uniciteit geldt altijd.
    /// </summary>
    /// <param name="avoid">Kaartjes links die liefst niet terugkomen (bv. uit een vorige vraag met dit thema).</param>
    public static List<string> Compose(KoppelenData d, Random rng, IReadOnlySet<string>? avoid = null)
    {
        var pool = Usable(d).ToList();
        List<KoppelenPaar> best = [];
        foreach (var gap in new[] { true, false })
            for (var attempt = 0; attempt < 200 && best.Count < QuestionRules.KoppelenPairs; attempt++)
            {
                // Eerst de paren die nog niet gezien zijn, in willekeurige volgorde.
                var order = pool.OrderBy(p => avoid?.Contains(p.Left) == true ? 1 : 0).ThenBy(_ => rng.Next()).ToList();
                var chosen = new List<KoppelenPaar>();
                foreach (var p in order)
                {
                    if (chosen.Count == QuestionRules.KoppelenPairs) break;
                    if (chosen.Any(c => Same(c.Left, p.Left) || Same(c.Right, p.Right))) continue;
                    if (gap && d.Numeric && d.MinGap > 0 && Number(p.Right) is { } v
                        && chosen.Any(c => Number(c.Right) is { } w && Math.Abs(v - w) < d.MinGap)) continue;
                    chosen.Add(p);
                }
                if (chosen.Count > best.Count) best = chosen;
            }
        return Encode(Shuffle(d, best, rng));
    }

    /// <summary>De paren die in een set mogen: ingevuld, zonder scheidingsteken en zonder weggever.</summary>
    private static IEnumerable<KoppelenPaar> Usable(KoppelenData d) =>
        (d.Pairs ?? []).Where(p => !string.IsNullOrWhiteSpace(p.Left) && !string.IsNullOrWhiteSpace(p.Right)
                                   && !$"{p.Left}{p.Right}{p.Sub}".Contains(Sep) && !Leaks(p)
                                   && (!d.Numeric || Number(p.Right) is not null));

    /// <summary>
    /// Zet de getrokken paren op het scherm: links in willekeurige volgorde, rechts ook (bij getallen van klein naar
    /// groot: dat verraadt niets, want links ligt door elkaar, en de speler zoekt sneller).
    /// </summary>
    private static Set Shuffle(KoppelenData d, List<KoppelenPaar> pairs, Random rng)
    {
        var left = pairs.OrderBy(_ => rng.Next()).ToList();
        var right = d.Numeric
            ? pairs.OrderBy(p => Number(p.Right) ?? 0).ToList()
            : pairs.OrderBy(_ => rng.Next()).ToList();
        // Nooit alle paren recht tegenover elkaar: dan zou de vraag zichzelf oplossen.
        if (left.Count > 1 && left.SequenceEqual(right)) left = [.. left.Skip(1), left[0]];
        return new Set(
            [.. left.Select(p => new KoppelenKaart(p.Left, string.IsNullOrWhiteSpace(p.Sub) ? null : p.Sub))],
            [.. right.Select(p => new KoppelenKaart(p.Right))],
            [.. left.Select(p => right.IndexOf(p))]);
    }

    /// <summary>De set als regels voor <see cref="IQuizQuestion.Choices"/>.</summary>
    public static List<string> Encode(Set set) =>
    [
        .. set.Right.Select(r => string.Join(Sep, RightTag, r.Text)),
        .. set.Left.Select((l, i) => string.Join(Sep, LeftTag, set.Answer[i].ToString(CultureInfo.InvariantCulture), l.Text, l.Sub ?? "")),
    ];

    /// <summary>De set uit <see cref="IQuizQuestion.Choices"/>; regels die niet te lezen zijn, vallen weg.</summary>
    public static Set Decode(IEnumerable<string> lines)
    {
        var parts = lines.Select(l => l.Split(Sep)).ToList();
        var right = parts.Where(x => x is [RightTag, _]).Select(x => new KoppelenKaart(x[1])).ToList();
        var left = parts.Where(x => x is [LeftTag, _, _, _] && int.TryParse(x[1], out var i) && i >= 0 && i < right.Count).ToList();
        return new Set(
            [.. left.Select(x => new KoppelenKaart(x[2], x[3].Length == 0 ? null : x[3]))],
            right,
            [.. left.Select(x => int.Parse(x[1], CultureInfo.InvariantCulture))]);
    }

    // ---------- Spelen ----------

    /// <summary>
    /// "2,0,-1,4,1" → per kaartje links de index rechts. Een waarde die geen geldige index is (geen getal, buiten de kolom)
    /// telt als een los kaartje, dus fout: de rest van het antwoord blijft staan. Null enkel als de gok niet één waarde
    /// per kaartje links heeft (dan is het geen antwoord op deze set). Dezelfde index rechts twee keer is geldig: hoogstens
    /// één ervan kan juist zijn.
    /// </summary>
    public static List<int>? ParseGuess(Set set, string guess)
    {
        var parts = guess.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != set.Left.Count) return null;
        return
        [
            .. parts.Select(part => int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) && i >= 0 && i < set.Right.Count
                ? i
                : QuestionRules.KoppelenNone),
        ];
    }

    /// <summary>Hoeveel kaartjes links aan het juiste kaartje rechts hangen.</summary>
    public static int Right(Set set, IReadOnlyList<int> picks) =>
        Enumerable.Range(0, Math.Min(set.Answer.Count, picks.Count)).Count(i => picks[i] == set.Answer[i]);

    /// <summary>Het moment van insturen (in seconden sinds de start), bewaard in <see cref="AttemptState.Skipped"/>.</summary>
    public static double SentAt(AttemptState a) => a.Skipped.FirstOrDefault() / 10.0;

    /// <summary>De punten van een ingestuurde poging; 0 als er niets ingestuurd werd.</summary>
    public static int Points(Set set, AttemptState a) =>
        a.Found.Count == 0 ? 0 : QuestionRules.KoppelenPoints(Right(set, a.Found), SentAt(a));

    /// <summary>Wat de speler ziet: de kolommen, en met <paramref name="reveal"/> (na afloop) ook zijn keuzes en de oplossing.</summary>
    public static KoppelenView View(KoppelenData d, Set set, AttemptState a, bool reveal) =>
        new(d.Theme, d.LeftLabel, d.RightLabel, set.Left, set.Right,
            reveal && a.Found.Count > 0 ? a.Found : null,
            reveal ? set.Answer : null);

    /// <summary>Eén regel per kaartje links voor overzichten: "✅ Cristiano Ronaldo → 7" of "❌ Lionel Messi → 10 (jij: 7)".</summary>
    public static List<string> Lines(Set set, IReadOnlyList<int> picks) =>
    [
        .. set.Left.Select((l, i) =>
        {
            var answer = set.Right[set.Answer[i]].Text;
            var pick = i < picks.Count ? picks[i] : QuestionRules.KoppelenNone;
            var mark = picks.Count == 0 ? "⌛ " : pick == set.Answer[i] ? "✅ " : "❌ ";
            var mine = picks.Count == 0 || pick == set.Answer[i] ? ""
                : pick == QuestionRules.KoppelenNone ? " (niet gekoppeld)"
                : $" (jij: {set.Right[pick].Text})";
            return $"{mark}{l.Text} → {answer}{mine}";
        }),
    ];

    /// <summary>Het antwoord als één regel: "Cristiano Ronaldo → 7 · Lionel Messi → 10 · …".</summary>
    public static string AnswerLine(Set set) =>
        string.Join(" · ", set.Left.Select((l, i) => $"{l.Text} → {set.Right[set.Answer[i]].Text}"));

    // ---------- Controles ----------

    /// <summary>
    /// Verraadt het kaartje rechts zijn partner? Ja als een woord van minstens <see cref="QuestionRules.KoppelenLeakWordLength"/>
    /// letters uit het kaartje links (of zijn regeltje) ook rechts staat, bv. "Charleroi" in "Stade du Pays de Charleroi".
    /// </summary>
    public static bool Leaks(KoppelenPaar p)
    {
        var right = Words(p.Right ?? "");
        return Words($"{p.Left} {p.Sub}").Any(right.Contains);
    }

    private static HashSet<string> Words(string text) =>
    [
        .. AnswerMatcher.Normalize(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= QuestionRules.KoppelenLeakWordLength),
    ];

    /// <summary>Een getal uit een kaartje rechts ("7", "1986", "157"), of null.</summary>
    public static double? Number(string? text) =>
        double.TryParse(text?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>Controles op een thema (naast de bron-eis bij goedkeuren).</summary>
    public static List<string> Problems(KoppelenData d)
    {
        var problems = new List<string>();
        var pairs = d.Pairs ?? [];
        if (string.IsNullOrWhiteSpace(d.Theme)) problems.Add("Geef het thema een naam (bv. \"Rugnummers\").");
        if (string.IsNullOrWhiteSpace(d.Question)) problems.Add("Geef het thema een vraag (bv. \"Welk rugnummer droeg hij?\").");
        if (string.IsNullOrWhiteSpace(d.LeftLabel) || string.IsNullOrWhiteSpace(d.RightLabel))
            problems.Add("Geef beide kolommen een naam (bv. \"Speler\" en \"Rugnummer\").");
        if (pairs.Count < QuestionRules.KoppelenMinPool)
            problems.Add($"Een thema heeft minstens {QuestionRules.KoppelenMinPool} paren (nu {pairs.Count}).");
        if (pairs.Any(p => string.IsNullOrWhiteSpace(p.Left) || string.IsNullOrWhiteSpace(p.Right)))
            problems.Add("Elk paar heeft een kaartje links en een kaartje rechts.");
        if (pairs.Any(p => $"{p.Left}{p.Right}{p.Sub}".Contains(Sep))) problems.Add($"Een kaartje mag geen \"{Sep}\" bevatten.");
        var twice = pairs.GroupBy(p => (p.Left ?? "").Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Key.Length > 0 && g.Count() > 1).Select(g => g.Key).ToList();
        if (twice.Count > 0) problems.Add($"Deze kaartjes links staan er twee keer in: {string.Join(", ", twice)}.");
        if (d.Numeric && pairs.Where(p => !string.IsNullOrWhiteSpace(p.Right)).FirstOrDefault(p => Number(p.Right) is null) is { } notNumber)
            problems.Add($"Dit thema heeft getallen, maar \"{notNumber.Right}\" ({notNumber.Left}) is geen getal.");
        if (d.MinGap < 0) problems.Add("De afstand tussen de getallen is nooit negatief.");
        var leaks = pairs.Where(p => !string.IsNullOrWhiteSpace(p.Left) && !string.IsNullOrWhiteSpace(p.Right) && Leaks(p))
            .Select(p => $"{p.Left} → {p.Right}").ToList();
        if (leaks.Count > 0) problems.Add($"Deze kaartjes rechts verraden hun partner: {string.Join(", ", leaks)}.");
        if (problems.Count == 0)
        {
            // Een set met één oplossing moet kunnen: genoeg verschillende kaartjes rechts.
            var distinct = Usable(d).Select(p => p.Right.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            if (distinct < QuestionRules.KoppelenPairs)
                problems.Add($"Er zijn minstens {QuestionRules.KoppelenPairs} verschillende kaartjes rechts nodig (nu {distinct}).");
        }
        return problems;
    }
}
