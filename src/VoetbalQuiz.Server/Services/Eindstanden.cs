using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Eindstand: een eindklassement (<see cref="EindstandData"/>) met één ontbrekende ploeg. Hier staat wat het type eigen
/// heeft: welke plaatsen als gat kunnen, het gat kiezen, de keuzes voor de hulplijn en ploegnamen herkennen (met de
/// clubnamen van <see cref="HetGat"/>). Gat en keuzes kiest de picker één keer per vraag, zodat iedereen hetzelfde gat
/// krijgt (<see cref="Data.IQuizQuestion.Blanks"/> en <see cref="Data.IQuizQuestion.Choices"/>).
/// </summary>
public static class Eindstanden
{
    /// <summary>
    /// De plaatsen die als gat kunnen: alle, behalve <see cref="QuestionRules.EindstandNeverGap"/>, en bij een
    /// kwalificatiegroep enkel de top <see cref="QuestionRules.EindstandQualifierTop"/>.
    /// </summary>
    public static List<int> Gaps(EindstandData d)
    {
        var top = d.Kind == QuestionRules.EindstandKwalificatie ? QuestionRules.EindstandQualifierTop : d.Rows.Count;
        return Enumerable.Range(0, Math.Min(top, d.Rows.Count))
            .Where(i => HetGat.Key(d.Rows[i].Team) != NeverGapKey)
            .ToList();
    }

    private static readonly string NeverGapKey = HetGat.Key(QuestionRules.EindstandNeverGap);

    /// <summary>Kiest het gat willekeurig uit de <see cref="Gaps"/>. -1 als er geen is.</summary>
    public static int PickGap(EindstandData d, Random rng) =>
        Gaps(d) is { Count: > 0 } gaps ? gaps[rng.Next(gaps.Count)] : -1;

    /// <summary>
    /// Kiest het gat voor een gewenste moeilijkheid: de plaats waarvoor tabel en plaats samen (zie
    /// <see cref="QuestionRules.EindstandDifficulty"/>) het dichtst bij <paramref name="target"/> liggen; bij gelijkspel willekeurig.
    /// </summary>
    public static int PickGap(EindstandData d, int tableStars, int target, Random rng) =>
        Gaps(d).OrderBy(i => Math.Abs(QuestionRules.EindstandDifficulty(tableStars, i + 1) - target))
            .ThenBy(_ => rng.Next())
            .DefaultIfEmpty(-1)
            .First();

    /// <summary>
    /// De keuzes voor de hulplijn: de ploeg van het gat en lokkers uit Decoys, geschud. Nooit een lokker die als een ploeg
    /// uit de tabel telt: "Ierland" is ook goed voor Noord-Ierland, die tik zou dan punten opleveren.
    /// </summary>
    public static List<string> PickChoices(EindstandData d, int gap, Random rng)
    {
        var decoys = d.Decoys.Where(x => !string.IsNullOrWhiteSpace(x) && !InTable(d, x))
            .DistinctBy(HetGat.Key)
            .OrderBy(_ => rng.Next())
            .Take(QuestionRules.GatChoices - 1);
        return [.. decoys.Append(d.Rows[gap].Team).OrderBy(_ => rng.Next())];
    }

    /// <summary>Telt deze naam als een ploeg uit de tabel (zelfde club, of een naam die als die ploeg goed is)?</summary>
    private static bool InTable(EindstandData d, string name) =>
        d.Rows.Any(r => !string.IsNullOrWhiteSpace(r.Team) && (HetGat.Key(r.Team) == HetGat.Key(name) || IsMatch(name, r)));

    /// <summary>Is deze gok de ploeg? Clubnamen zoals bij Het Gat ("Racing Genk" is KRC Genk), plus de eigen andere namen.</summary>
    public static bool IsMatch(string? guess, EindstandPloeg row) =>
        HetGat.IsMatch(guess, row.Team) || AnswerMatcher.IsMatch(guess, row.Team, row.Aliases ?? [], surname: false);

    /// <summary>"Jupiler Pro League · 2008-09" of "WK 2018 · groep G".</summary>
    public static string Title(EindstandData d) =>
        string.Join(" · ", new[] { d.Competition, d.Season }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()));

    /// <summary>Wat de speler ziet: alle rijen, het gat zonder naam (tenzij <paramref name="reveal"/>), en de keuzes na de hulplijn.</summary>
    public static EindstandView View(EindstandData d, int gap, List<string>? choices, bool reveal) =>
        new(Title(d), d.Note,
            d.Rows.Select((r, i) => new EindstandRij(i + 1, i == gap && !reveal ? null : r.Team, r.Points, i == gap)).ToList(),
            choices);

    /// <summary>Controles op de inhoud van een tabel.</summary>
    public static List<string> Problems(EindstandData d)
    {
        var problems = new List<string>();
        var rows = d.Rows ?? [];
        if (string.IsNullOrWhiteSpace(d.Competition) || string.IsNullOrWhiteSpace(d.Season)) problems.Add("Vul competitie en seizoen (of groep) in.");
        if (d.Kind is not (QuestionRules.EindstandCompetitie or QuestionRules.EindstandEindronde or QuestionRules.EindstandKwalificatie))
            problems.Add("Kies de soort: competitie, eindronde of kwalificatie.");
        if (rows.Count is < QuestionRules.EindstandMinRows or > QuestionRules.EindstandMaxRows)
            problems.Add($"Een tabel heeft {QuestionRules.EindstandMinRows} tot {QuestionRules.EindstandMaxRows} ploegen (nu {rows.Count}).");
        if (rows.Any(r => string.IsNullOrWhiteSpace(r.Team))) problems.Add("Elke rij heeft een ploeg nodig.");
        else if (rows.Select(r => HetGat.Key(r.Team)).Distinct().Count() != rows.Count) problems.Add("Een ploeg staat twee keer in de tabel.");
        if (rows.Any(r => r.Points < 0)) problems.Add("Punten kunnen niet negatief zijn.");
        for (var i = 1; i < rows.Count; i++)
            if (rows[i].Points > rows[i - 1].Points)
            {
                problems.Add($"Plaats {i + 1} heeft meer punten dan plaats {i}: zet de ploegen in de volgorde van de stand.");
                break;
            }
        var decoys = (d.Decoys ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        var d2 = d with { Rows = rows };
        if (decoys.FirstOrDefault(x => InTable(d2, x)) is { } clash)
            problems.Add($"De lokker \"{clash}\" staat al in de tabel of telt als een ploeg uit de tabel.");
        if (decoys.Where(x => !InTable(d2, x)).Select(HetGat.Key).Distinct().Count() < QuestionRules.GatChoices - 1)
            problems.Add($"Geef minstens {QuestionRules.GatChoices - 1} lokkers voor de hulplijn.");
        if (rows.Count > 0 && rows.All(r => !string.IsNullOrWhiteSpace(r.Team)) && Gaps(d).Count == 0)
            problems.Add("Geen enkele plaats kan het gat zijn.");
        if (rows.All(r => !string.IsNullOrWhiteSpace(r.Team)) && NoteNames(d2) is { Count: > 0 } named)
            problems.Add($"De noot noemt {string.Join(", ", named)}: die ploeg kan het gat zijn en de noot staat tijdens het spelen in beeld. Gebruik plaatsnummers.");
        return problems;
    }

    /// <summary>
    /// De ploegen die het gat kunnen zijn (<see cref="Gaps"/>) en die de noot bij naam noemt, ook met een andere naam
    /// ("Genk" voor KRC Genk). De noot staat tijdens het spelen naast de titel, dus zo'n noot verklapt het antwoord.
    /// </summary>
    private static List<string> NoteNames(EindstandData d)
    {
        var note = $" {AnswerMatcher.Normalize(d.Note)} ";
        if (note.Trim().Length == 0) return [];
        return Gaps(d).Select(i => d.Rows[i])
            .Where(r => HetGat.Variants(r.Team).Concat((r.Aliases ?? []).Select(AnswerMatcher.Normalize)).Append(AnswerMatcher.Normalize(r.Team))
                .Any(name => name.Length > 0 && note.Contains($" {name} ")))
            .Select(r => r.Team)
            .ToList();
    }
}
