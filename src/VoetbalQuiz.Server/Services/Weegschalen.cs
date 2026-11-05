using System.Globalization;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// De Weegschaal: een maatstaf (<see cref="WeegschaalData"/>) waaruit de server zelf weegschalen samenstelt. Hier staat
/// wat het type eigen is: samenstellen, de controles, de punten en wat de speler te zien krijgt.
///
/// De samenstelling ligt vast in de vraag zelf (<see cref="IQuizQuestion.Choices"/>), met namen én getallen: zo krijgt
/// iedereen dezelfde weegschalen, en blijft een gespeelde vraag kloppen als de getallen van de maatstaf later
/// bijgewerkt worden (interlands van actieve spelers). Eén regel per speler: "weegschaal|kant|getal|naam".
///
/// De poging: <see cref="AttemptState.Found"/> houdt per gewogen weegschaal de gekozen kant bij,
/// <see cref="AttemptState.Skipped"/> het moment van die tik (in tienden van seconden sinds de start).
/// </summary>
public static class Weegschalen
{
    private const char Sep = '|';

    /// <summary>Eén weegschaal: de spelers links en rechts, met hun getal.</summary>
    public record Schaal(List<WeegschaalSpeler> Left, List<WeegschaalSpeler> Right)
    {
        public double LeftTotal => Left.Sum(p => p.Value);
        public double RightTotal => Right.Sum(p => p.Value);

        /// <summary>De zwaarste kant. Gelijk komt niet voor (zie <see cref="Compose"/>); mocht het toch, dan telt links.</summary>
        public int Heavier => RightTotal > LeftTotal ? QuestionRules.WeegschaalRight : QuestionRules.WeegschaalLeft;
    }

    // ---------- Samenstellen ----------

    /// <summary>
    /// Stelt <see cref="QuestionRules.WeegschaalScales"/> weegschalen samen. Per weegschaal een vorm uit
    /// <see cref="QuestionRules.WeegschaalShapes"/> (de kleine kant links of rechts), een verschil dat ruim genoeg maar
    /// niet te groot is (<see cref="QuestionRules.WeegschaalFair"/>), en liefst spelers die nog niet op een eerdere
    /// weegschaal van deze vraag stonden. Lukt een vorm niet, dan een andere; lukt geen enkele, dan het kleinste verschil
    /// boven het minimum, en anders het grootste verschil dat er is (nooit gelijk).
    /// </summary>
    /// <param name="avoid">Namen die liefst niet terugkomen (de vorige vraag met deze maatstaf in dezelfde reeks).</param>
    public static List<string> Compose(WeegschaalData d, Random rng, IReadOnlySet<string>? avoid = null)
    {
        var players = d.Players.Where(p => p.Value >= 0).ToList();
        var used = Enumerable.Range(0, players.Count).Where(i => avoid?.Contains(players[i].Name) == true).ToHashSet();
        var scales = new List<Schaal>();
        for (var s = 0; s < QuestionRules.WeegschaalScales; s++)
        {
            // Eerst een vorm volgens de kansen van WeegschaalShapes, daarna de andere als terugval.
            var first = QuestionRules.WeegschaalShapes[rng.Next(QuestionRules.WeegschaalShapes.Length)];
            var shapes = QuestionRules.WeegschaalShapes.Distinct().Where(x => x != first).OrderBy(_ => rng.Next()).Prepend(first).ToList();
            (int[] Small, int[] Big)? pick = null;
            (int[] Small, int[] Big, double Gap, bool Enough)? closest = null;
            foreach (var (small, big) in shapes)
            {
                if (small + big > players.Count) continue;
                var valid = new List<(int[] Small, int[] Big, int Reused)>();
                for (var attempt = 0; attempt < 400; attempt++)
                {
                    var fresh = Enumerable.Range(0, players.Count).Where(i => !used.Contains(i)).ToList();
                    var pool = fresh.Count >= small + big ? fresh : Enumerable.Range(0, players.Count).ToList();
                    var chosen = pool.OrderBy(_ => rng.Next()).Take(small + big).ToArray();
                    var (a, b) = (chosen[..small], chosen[small..]);
                    var (ta, tb) = (a.Sum(i => players[i].Value), b.Sum(i => players[i].Value));
                    var diff = Math.Abs(ta - tb);
                    if (diff == 0) continue;
                    var gap = diff / Math.Max(ta, tb);
                    // Terugval: liefst het kleinste verschil boven het minimum, anders het grootste dat er is.
                    var enough = diff >= QuestionRules.WeegschaalMinDifference;
                    if (closest is not { } c0 || (enough, c0.Enough) switch
                        {
                            (true, false) => true,
                            (true, true) => gap < c0.Gap,
                            (false, false) => gap > c0.Gap,
                            _ => false,
                        })
                        closest = (a, b, gap, enough);
                    if (QuestionRules.WeegschaalFair(ta, tb)) valid.Add((a, b, chosen.Count(used.Contains)));
                }
                if (valid.Count == 0) continue;
                var least = valid.Min(v => v.Reused);
                var best = valid.Where(v => v.Reused == least).ToList();
                var one = best[rng.Next(best.Count)];
                pick = (one.Small, one.Big);
                break;
            }
            if (pick is null && closest is { } c) pick = (c.Small, c.Big);
            if (pick is not { } p) break;

            used.UnionWith(p.Small);
            used.UnionWith(p.Big);
            // In de volgorde van de trekking, niet gesorteerd: de zwaarste bovenaan zou al een hint zijn.
            var smallSide = p.Small.Select(i => players[i]).ToList();
            var bigSide = p.Big.Select(i => players[i]).ToList();
            // De kleine kant links of rechts: anders weet je bij een topper alleen al waar hij staat.
            scales.Add(rng.Next(2) == 0 ? new Schaal(smallSide, bigSide) : new Schaal(bigSide, smallSide));
        }
        return Encode(scales);
    }

    /// <summary>De weegschalen als regels voor <see cref="IQuizQuestion.Choices"/>.</summary>
    public static List<string> Encode(List<Schaal> scales) =>
    [
        .. scales.SelectMany((s, i) =>
            s.Left.Select(p => Line(i, QuestionRules.WeegschaalLeft, p))
                .Concat(s.Right.Select(p => Line(i, QuestionRules.WeegschaalRight, p)))),
    ];

    private static string Line(int scale, int side, WeegschaalSpeler p) =>
        string.Join(Sep, scale, side, p.Value.ToString(CultureInfo.InvariantCulture), p.Name);

    /// <summary>De weegschalen uit <see cref="IQuizQuestion.Choices"/>; regels die niet te lezen zijn, vallen weg.</summary>
    public static List<Schaal> Decode(IEnumerable<string> lines)
    {
        var parsed = lines.Select(l => l.Split(Sep, 4))
            .Where(x => x.Length == 4 && int.TryParse(x[0], out _) && int.TryParse(x[1], out _)
                        && double.TryParse(x[2], NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            .Select(x => (Scale: int.Parse(x[0]), Side: int.Parse(x[1]),
                Player: new WeegschaalSpeler(x[3], double.Parse(x[2], CultureInfo.InvariantCulture))))
            .ToList();
        return
        [
            .. parsed.GroupBy(x => x.Scale).OrderBy(g => g.Key)
                .Select(g => new Schaal(
                    [.. g.Where(x => x.Side == QuestionRules.WeegschaalLeft).Select(x => x.Player)],
                    [.. g.Where(x => x.Side == QuestionRules.WeegschaalRight).Select(x => x.Player)])),
        ];
    }

    // ---------- Spelen ----------

    /// <summary>"2:1" → weegschaal 2, kant 1. Null zonder geldige getallen.</summary>
    public static (int Scale, int Side)? ParseGuess(string guess) =>
        guess.Split(QuestionRules.KaartPinPrefix, 2) is [var scale, var side] && int.TryParse(scale, out var s)
        && int.TryParse(side, out var k) && k is QuestionRules.WeegschaalLeft or QuestionRules.WeegschaalRight
            ? (s, k)
            : null;

    /// <summary>Hoeveel seconden de speler op weegschaal <paramref name="scale"/> deed: vanaf het einde van de pauze na de vorige.</summary>
    public static double SecondsOn(AttemptState a, int scale)
    {
        var at = a.Skipped.ElementAtOrDefault(scale) / 10.0;
        var start = scale == 0 ? 0 : a.Skipped.ElementAtOrDefault(scale - 1) / 10.0 + QuestionRules.WeegschaalRevealSeconds;
        return Math.Max(0, at - start);
    }

    /// <summary>De punten van weegschaal <paramref name="scale"/>: 0 als ze fout of niet gewogen is.</summary>
    public static int PointsOf(List<Schaal> scales, AttemptState a, int scale) =>
        scale < a.Found.Count && scale < scales.Count && a.Found[scale] == scales[scale].Heavier
            ? QuestionRules.WeegschaalPoints(scale, SecondsOn(a, scale))
            : 0;

    public static int Points(List<Schaal> scales, AttemptState a) => Enumerable.Range(0, scales.Count).Sum(i => PointsOf(scales, a, i));

    public static int Right(List<Schaal> scales, AttemptState a) =>
        Enumerable.Range(0, Math.Min(scales.Count, a.Found.Count)).Count(i => a.Found[i] == scales[i].Heavier);

    /// <summary>
    /// Wat de speler ziet: de gewogen weegschalen met getallen, de huidige met enkel namen, nooit de volgende. Met
    /// <paramref name="reveal"/> (na afloop) alles gewogen.
    /// </summary>
    public static WeegschaalView View(WeegschaalData d, List<Schaal> scales, AttemptState a, DateOnly? asOf, bool reveal)
    {
        var weighed = reveal ? scales.Count : Math.Min(a.Found.Count, scales.Count);
        var current = !reveal && weighed < scales.Count ? scales[weighed] : null;
        return new WeegschaalView(d.Unit, Math.Min(weighed + 1, scales.Count), scales.Count,
            [.. scales.Take(weighed).Select((s, i) => Weighed(s, i < a.Found.Count ? a.Found[i] : null, PointsOf(scales, a, i)))],
            current is null ? null : new WeegschaalSchaal(Names(current.Left, false), Names(current.Right, false)),
            Points(scales, a), asOf is { } date ? $"Stand op {date.Day}/{date.Month}/{date.Year}" : null);
    }

    private static WeegschaalSchaal Weighed(Schaal s, int? pick, int points) =>
        new(Names(s.Left, true), Names(s.Right, true), s.LeftTotal, s.RightTotal, s.Heavier, pick, pick is null ? null : points);

    private static List<WeegschaalNaam> Names(List<WeegschaalSpeler> side, bool values) =>
        [.. side.Select(p => new WeegschaalNaam(p.Name, values ? p.Value : null))];

    /// <summary>Eén regel per weegschaal voor overzichten: "✅ A + B + C (213) tegen D + E + F (198)".</summary>
    public static string Line(Schaal s, int? pick, string unit)
    {
        var mark = pick is null ? "⌛ " : pick == s.Heavier ? "✅ " : "❌ ";
        return $"{mark}{Side(s.Left)} ({Number(s.LeftTotal)}) tegen {Side(s.Right)} ({Number(s.RightTotal)} {unit})";
    }

    private static string Side(List<WeegschaalSpeler> side) => string.Join(" + ", side.Select(p => p.Name));

    public static string Number(double value) => value.ToString("#,0.#", CultureInfo.GetCultureInfo("nl-BE"));

    // ---------- Controles ----------

    /// <summary>Controles op een maatstaf (naast de bron-eis bij goedkeuren).</summary>
    public static List<string> Problems(WeegschaalData d)
    {
        var problems = new List<string>();
        var players = d.Players ?? [];
        if (string.IsNullOrWhiteSpace(d.Question)) problems.Add("Geef de maatstaf een vraag (bv. \"Wie heeft samen de meeste interlands voor België?\").");
        if (string.IsNullOrWhiteSpace(d.Unit)) problems.Add("Geef een eenheid (bv. \"interlands\", \"goals\", \"mln €\").");
        if (players.Count < QuestionRules.WeegschaalMinPlayers)
            problems.Add($"Een maatstaf heeft minstens {QuestionRules.WeegschaalMinPlayers} spelers (nu {players.Count}).");
        if (players.Any(p => string.IsNullOrWhiteSpace(p.Name))) problems.Add("Elke speler heeft een naam.");
        if (players.Any(p => p.Name?.Contains(Sep) == true)) problems.Add($"Een naam mag geen \"{Sep}\" bevatten.");
        if (players.Any(p => p.Value < 0 || double.IsNaN(p.Value))) problems.Add("Een getal is nooit negatief.");
        var twice = players.GroupBy(p => (p.Name ?? "").Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (twice.Count > 0) problems.Add($"Deze spelers staan er twee keer in: {string.Join(", ", twice)}.");
        if (players.Count > 0 && players.Select(p => p.Value).Distinct().Count() == 1) problems.Add("Niet alle getallen mogen gelijk zijn.");
        return problems;
    }
}
