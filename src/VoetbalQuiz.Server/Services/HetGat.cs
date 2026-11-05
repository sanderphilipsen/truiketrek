using System.Text.RegularExpressions;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Het Gat: een carrièrepad (<see cref="CarriereData"/>) met één ontbrekende club. Hier staat wat het type eigen heeft:
/// een clubregel lezen ("Southampton (2014–2015, huur)"), clubnamen herkennen ("Spurs" is Tottenham Hotspur), het gat
/// kiezen en de lokkers voor de hulplijn zoeken. Gat en keuzes kiest de picker één keer per vraag, zodat iedereen
/// hetzelfde gat krijgt (<see cref="Data.IQuizQuestion.Blanks"/> en <see cref="Data.IQuizQuestion.Choices"/>).
/// </summary>
public static partial class HetGat
{
    /// <summary>Een regel uit een carrièrepad: de club, de jaren en of het een huurbeurt is.</summary>
    public record Station(string Club, string Years, bool Loan);

    /// <summary>"Southampton (2014–2015, huur)" → Southampton, 2014–2015, huur. Een regel zonder jaren is enkel een club.</summary>
    public static Station Parse(string line)
    {
        var m = LinePattern().Match(line.Trim());
        return m.Success
            ? new Station(m.Groups["club"].Value.Trim(), m.Groups["years"].Value, m.Groups["note"].Value.Contains("huur", StringComparison.OrdinalIgnoreCase))
            : new Station(line.Trim(), "", false);
    }

    [GeneratedRegex(@"^(?<club>.+?) \((?<years>\d{4}(?:[–-]\d{4}|[–-])?)(?:, (?<note>[^)]*))?\)$")]
    private static partial Regex LinePattern();

    /// <summary>
    /// Voorvoegsels en afkortingen die niemand typt: "KRC Genk" is Genk, "AC Milan" is Milan, "1. FC Köln" is Köln.
    /// Een cijfer valt ook weg ("Schalke 04"). Blijft er niets over ("Sporting CP"), dan telt de hele naam.
    /// </summary>
    private static readonly HashSet<string> Affixes =
    [
        "fc", "afc", "cf", "sc", "sv", "ac", "as", "aa", "ss", "ssc", "rc", "rcd", "cd", "ud", "sd", "kv", "kaa", "krc", "rsc",
        "kvc", "kfc", "ksk", "kas", "rfc", "ogc", "vfl", "vfb", "tsg", "bsc", "if", "fk", "sk", "bk", "cp", "k", "r", "royal",
        "club", "olympique", "sporting",
    ];

    /// <summary>
    /// Achtervoegsels die je mag weglaten bij het typen ("Newcastle" voor Newcastle United). Ze tellen niet voor de
    /// sleutel van een club: Bristol City en Bristol Rovers blijven twee clubs.
    /// </summary>
    private static readonly HashSet<string> Suffixes = ["united", "city", "hotspur", "albion", "rovers", "wanderers", "county", "athletic"];

    /// <summary>Wat na het weglaten van een achtervoegsel overblijft, maar meerdere clubs aanwijst: dan niet aanvaarden.</summary>
    private static readonly HashSet<string> Ambiguous = ["manchester", "bristol", "sheffield", "west", "stoke"];

    /// <summary>
    /// Eén woord uit een clubnaam is ook goed ("AGOVV" voor AGOVV Apeldoorn, "Hamburger" voor Hamburger SV), als het
    /// minstens zo lang is en niet bij meerdere clubs hoort: een stad met meerdere clubs ("Brugge", "Madrid") of een
    /// woord dat veel clubs dragen ("Racing", "Borussia").
    /// </summary>
    private const int MinWordLength = 5;

    private static readonly HashSet<string> SharedWords =
    [
        "brugge", "madrid", "manchester", "milan", "milano", "london", "londen", "bristol", "sheffield", "glasgow", "lissabon",
        "lisbon", "istanbul", "buenos", "aires", "paulo", "paris", "munchen", "munich", "luik", "liege", "antwerpen", "rotterdam",
        "eindhoven", "amsterdam", "praag", "moskou", "moscow", "kiev", "kyiv", "belgrado", "turijn", "torino", "sevilla", "genua",
        "lyon", "brussel", "bruxelles", "racing", "borussia", "eintracht", "atletico", "deportivo", "dynamo", "dinamo", "spartak",
        "sparta", "lokomotiv", "union", "rapid", "young", "inter", "saint", "sankt", "stade", "rangers", "queens", "park", "nacional",
        "athletico", "olimpia", "universidad", "independiente", "esporte", "clube", "sport", "sporting", "football", "calcio",
        "beveren", "lierse", "lommel", "molenbeek", "mechelen",
    ];

    /// <summary>
    /// Clubs met meerdere namen: de eerste is de naam die het spel toont als lokker, de rest is ook goed. Namen die
    /// <see cref="Affixes"/> al gelijk maakt ("KRC Genk" en "Genk") staan er niet in.
    /// </summary>
    private static readonly string[][] Aliases =
    [
        ["Standard", "Standard Luik", "Standard de Liège", "Standard Liège"],
        ["Sint-Truiden", "STVV", "Sint-Truidense VV", "Sint-Truidense"],
        ["Anderlecht", "RSCA"],
        ["KRC Genk", "Racing Genk"],
        ["KV Mechelen", "KVM", "Malinwa"],
        ["KV Oostende", "KVO"],
        ["KV Kortrijk", "KVK"],
        ["Zulte Waregem", "SVZW", "Essevee"],
        ["FCV Dender", "Dender EH"],
        ["RWDM", "RWD Molenbeek", "Molenbeek", "RWDM Brussels"],
        ["OH Leuven", "Oud-Heverlee Leuven", "OHL"],
        ["Union SG", "Union Sint-Gillis", "Union Saint-Gilloise", "Union"],
        ["Germinal Beerschot", "GBA"],
        ["Beerschot", "Beerschot VA", "Beerschot AC", "Beerschot-Wilrijk"],
        ["Antwerp", "Royal Antwerp", "Antwerpen", "RAFC"],
        ["Mouscron", "Moeskroen", "Excel Moeskroen", "Royal Excel Mouscron"],
        ["Charleroi", "Sporting Charleroi", "Sporting de Charleroi"],
        ["Eupen", "AS Eupen", "KAS Eupen"],
        ["Waasland-Beveren", "Waasland Beveren"],
        ["RFC Liège", "RFC Luik", "FC Luik"],
        ["Inter", "Internazionale", "Inter Milan", "Inter Milaan"],
        ["AC Milan", "Milan", "AC Milaan"],
        ["Juventus", "Juve"],
        ["Napoli", "Napels"],
        ["AS Roma", "Roma", "AS Rome"],
        ["Lazio", "Lazio Roma", "Lazio Rome"],
        ["Manchester United", "Man United", "Man Utd"],
        ["Manchester City", "Man City"],
        ["Tottenham Hotspur", "Tottenham", "Spurs"],
        ["Paris Saint-Germain", "PSG", "Paris SG", "Paris"],
        ["Olympique Marseille", "Marseille", "OM"],
        ["Olympique Lyon", "Lyon", "Olympique Lyonnais", "OL"],
        ["Bayern München", "Bayern", "Bayern Munich", "Bayern Munchen"],
        ["Borussia Dortmund", "Dortmund", "BVB"],
        ["Borussia Mönchengladbach", "Mönchengladbach", "Gladbach"],
        ["Bayer Leverkusen", "Leverkusen"],
        ["Hamburger SV", "Hamburg", "HSV"],
        ["Eintracht Frankfurt", "Frankfurt"],
        ["Werder Bremen", "Bremen"],
        ["Hertha BSC", "Hertha", "Hertha Berlijn", "Hertha Berlin"],
        ["1. FC Köln", "Keulen", "Cologne"],
        ["Hoffenheim", "TSG Hoffenheim", "1899 Hoffenheim"],
        ["Kaiserslautern", "1. FC Kaiserslautern"],
        ["Real Madrid", "Real"],
        ["FC Barcelona", "Barcelona", "Barça", "Barca"],
        ["Atlético Madrid", "Atlético", "Atletico Madrid", "Atletico"],
        ["Deportivo La Coruña", "Deportivo", "Depor"],
        ["Sporting CP", "Sporting Lissabon", "Sporting Lisbon", "Sporting Portugal"],
        ["Benfica", "SL Benfica"],
        ["FC Porto", "Porto"],
        ["PSV", "PSV Eindhoven"],
        ["AZ", "AZ Alkmaar"],
        ["Ajax", "Ajax Amsterdam"],
        ["Feyenoord", "Feyenoord Rotterdam"],
        ["SC Heerenveen", "Heerenveen"],
        ["Rode Ster Belgrado", "Rode Ster", "Crvena Zvezda", "Red Star Belgrade"],
        ["Spartak Moskou", "Spartak", "Spartak Moscow"],
        ["Zenit Sint-Petersburg", "Zenit", "Zenit St. Petersburg"],
        ["Dynamo Kiev", "Dynamo Kyiv", "Dinamo Kiev"],
        ["Sparta Praag", "Sparta Prague", "Sparta"],
        ["Galatasaray", "Gala"],
        ["Fenerbahçe", "Fener"],
        ["İstanbul Başakşehir", "Başakşehir", "Basaksehir"],
        ["Celtic", "Celtic Glasgow"],
        ["Rangers", "Glasgow Rangers"],
        ["Queens Park Rangers", "QPR"],
        ["West Ham United", "West Ham"],
        ["West Bromwich Albion", "West Brom", "WBA"],
        ["Brighton & Hove Albion", "Brighton"],
        ["Wolverhampton Wanderers", "Wolves", "Wolverhampton"],
        ["Nottingham Forest", "Forest", "Nottingham"],
        ["Los Angeles FC", "LAFC"],
        ["LA Galaxy", "Los Angeles Galaxy", "Galaxy"],
        ["New York Red Bulls", "Red Bulls", "MetroStars"],
        ["Inter Miami", "Miami"],
        ["Shanghai Shenhua", "Shenhua"],
    ];

    /// <summary>Alle namen (zonder voorvoegsels) per club: elke naam uit <see cref="Aliases"/> wijst naar de eerste van zijn rij.</summary>
    private static readonly Dictionary<string, string> AliasKey = Aliases
        .SelectMany(row => row.Select(name => (Name: Strip(AnswerMatcher.Normalize(name)), Key: Strip(AnswerMatcher.Normalize(row[0])))))
        .GroupBy(x => x.Name).ToDictionary(g => g.Key, g => g.First().Key);

    /// <summary>De naam zonder <see cref="Affixes"/> en cijfers (al genormaliseerd); blijft er niets over, dan de naam zelf.</summary>
    private static string Strip(string normalized)
    {
        var words = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => !Affixes.Contains(w) && !w.All(char.IsDigit)).ToList();
        return words.Count == 0 ? normalized : string.Join(' ', words);
    }

    /// <summary>
    /// De sleutel van een club: twee namen met dezelfde sleutel zijn dezelfde club ("KRC Genk" en "Genk", "Standard" en
    /// "Standard Luik"). Gebruikt om het gat en de lokkers te kiezen.
    /// </summary>
    public static string Key(string club)
    {
        var stripped = Strip(AnswerMatcher.Normalize(club));
        return AliasKey.GetValueOrDefault(stripped, stripped);
    }

    /// <summary>Wat ook goed is voor deze club: de andere namen uit <see cref="Aliases"/>, zonder voorvoegsels, en zonder achtervoegsel.</summary>
    public static List<string> Variants(string club)
    {
        var key = Key(club);
        var stripped = Strip(AnswerMatcher.Normalize(club));
        var names = new HashSet<string> { stripped, key };
        names.UnionWith(stripped.Split(' ').Where(w => w.Length >= MinWordLength && !SharedWords.Contains(w) && !Suffixes.Contains(w)));
        names.UnionWith(AliasKey.Where(x => x.Value == key).Select(x => x.Key));
        foreach (var name in names.ToList())
        {
            var words = name.Split(' ');
            if (words.Length > 1 && Suffixes.Contains(words[^1]) && string.Join(' ', words[..^1]) is var shorter && !Ambiguous.Contains(shorter))
                names.Add(shorter);
        }
        return [.. names];
    }

    /// <summary>Is deze gok de club van het gat?</summary>
    public static bool IsMatch(string? guess, string club) => AnswerMatcher.IsMatch(guess, club, Variants(club), surname: false);

    /// <summary>
    /// De plaatsen die als gat kunnen: nooit de eerste of de laatste club, geen huurbeurt en geen club die nog eens in het
    /// pad staat (dan verraadt het pad zichzelf). Een pad met minder dan <see cref="QuestionRules.GatMinClubs"/> clubs heeft er geen.
    /// </summary>
    public static List<int> Gaps(CarriereData d)
    {
        if (d.Clubs.Count < QuestionRules.GatMinClubs) return [];
        var stations = d.Clubs.Select(Parse).ToList();
        var keys = stations.Select(s => Key(s.Club)).ToList();
        return Enumerable.Range(1, stations.Count - 2)
            .Where(i => !stations[i].Loan && keys.Count(k => k == keys[i]) == 1)
            .ToList();
    }

    /// <summary>In hoeveel paden elke club voorkomt (op sleutel): hoe vaker, hoe bekender.</summary>
    public static Dictionary<string, int> ClubCounts(IEnumerable<CarriereData> paths) =>
        paths.SelectMany(p => p.Clubs.Select(c => Key(Parse(c).Club)).Distinct())
            .GroupBy(k => k).ToDictionary(g => g.Key, g => g.Count());

    /// <summary>
    /// Kiest het gat: willekeurig uit de <see cref="Gaps"/>, met voorrang voor een gekende club (zie
    /// <see cref="QuestionRules.GatKnownClub"/>). -1 als het pad geen gat heeft.
    /// </summary>
    public static int PickGap(CarriereData d, IReadOnlyDictionary<string, int> counts, Random rng)
    {
        var gaps = Gaps(d);
        if (gaps.Count == 0) return -1;
        var known = gaps.Where(i => counts.GetValueOrDefault(Key(Parse(d.Clubs[i]).Club)) >= QuestionRules.GatKnownClub).ToList();
        var pool = known.Count > 0 ? known : gaps;
        return pool[rng.Next(pool.Count)];
    }

    /// <summary>Hoe bekend de club op plaats <paramref name="index"/> is, in sterren (zie <see cref="QuestionRules.GatClubStars"/>).</summary>
    public static int ClubStars(CarriereData d, int index, IReadOnlyDictionary<string, int> counts) =>
        QuestionRules.GatClubStars(counts.GetValueOrDefault(Key(Parse(d.Clubs[index]).Club)));

    /// <summary>
    /// Kiest het gat voor een gewenste moeilijkheid: de plaats waarvoor speler en club samen (zie
    /// <see cref="QuestionRules.GatDifficulty"/>) het dichtst bij <paramref name="target"/> liggen; bij gelijkspel
    /// willekeurig. -1 als het pad geen gat heeft.
    /// </summary>
    public static int PickGap(CarriereData d, IReadOnlyDictionary<string, int> counts, int playerStars, int target, Random rng) =>
        Gaps(d).OrderBy(i => Math.Abs(QuestionRules.GatDifficulty(playerStars, ClubStars(d, i, counts)) - target))
            .ThenBy(_ => rng.Next())
            .DefaultIfEmpty(-1)
            .First();

    /// <summary>
    /// De keuzes voor de hulplijn: de club van het gat en drie lokkers, geschud. Een goede lokker is een club die in andere
    /// paden naast de club van het gat of zijn buren staat (zelfde niveau, zelfde competitie), en nooit een club die al
    /// in het pad staat. Zijn er te weinig, dan vullen de bekendste clubs aan.
    /// </summary>
    public static List<string> PickChoices(CarriereData d, int gap, IReadOnlyList<CarriereData> paths, Random rng)
    {
        var stations = d.Clubs.Select(Parse).ToList();
        var answer = stations[gap].Club;
        var answerKey = Key(answer);
        var inPath = stations.Select(s => Key(s.Club)).ToHashSet();
        var neighbours = new[] { gap - 1, gap + 1 }.Where(i => i >= 0 && i < stations.Count).Select(i => Key(stations[i].Club)).ToHashSet();

        var score = new Dictionary<string, int>();
        var names = new Dictionary<string, Dictionary<string, int>>();
        foreach (var path in paths)
        {
            var clubs = path.Clubs.Select(c => Parse(c).Club).ToList();
            var keys = clubs.Select(Key).ToList();
            var weight = (keys.Contains(answerKey) ? 2 : 0) + (keys.Any(neighbours.Contains) ? 1 : 0);
            foreach (var (club, key) in clubs.Zip(keys))
            {
                if (inPath.Contains(key)) continue;
                score[key] = score.GetValueOrDefault(key) + weight;
                // De naam die het vaakst gebruikt wordt, staat op de knop.
                var counts = names.TryGetValue(key, out var c) ? c : names[key] = [];
                counts[club] = counts.GetValueOrDefault(club) + 1;
            }
        }

        string Name(string key) => names[key].OrderByDescending(x => x.Value).ThenBy(x => x.Key).First().Key;
        var candidates = score.Keys.Where(k => !IsMatch(Name(k), answer)).ToList();
        var close = candidates.Where(k => score[k] > 0).OrderByDescending(k => score[k]).ThenBy(k => k).Take(10).ToList();
        var decoys = close.OrderBy(_ => rng.Next()).Take(QuestionRules.GatChoices - 1).ToList();
        var popular = candidates.Except(decoys).OrderByDescending(k => names[k].Values.Sum()).ThenBy(k => k);
        decoys.AddRange(popular.Take(QuestionRules.GatChoices - 1 - decoys.Count));
        return [.. decoys.Select(Name).Append(answer).OrderBy(_ => rng.Next())];
    }

    /// <summary>
    /// Wat de speler ziet: alle stations, het gat zonder club (tenzij <paramref name="reveal"/>), en de keuzes als hij
    /// de hulplijn vroeg.
    /// </summary>
    public static GatView View(CarriereData d, int gap, List<string>? choices, bool reveal) =>
        new(d.Answer,
            d.Clubs.Select(Parse).Select((s, i) => new GatStation(i == gap && !reveal ? null : s.Club, s.Years, s.Loan, i == gap)).ToList(),
            choices);

    /// <summary>
    /// Het Carrièrepad als dezelfde lijn: de eerste <paramref name="visible"/> clubs, zonder gat en zonder de speler (die
    /// moet je raden), tenzij <paramref name="reveal"/>.
    /// </summary>
    public static GatView Career(CarriereData d, int visible, bool reveal) =>
        new(reveal ? d.Answer : null,
            d.Clubs.Take(visible).Select(Parse).Select(s => new GatStation(s.Club, s.Years, s.Loan, false)).ToList(),
            null);
}
