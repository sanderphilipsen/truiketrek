namespace VoetbalQuiz.Shared;

// ---------- Spelersbeheer ----------

/// <summary>Enkel goedgekeurde spelers komen in de quiz. Nieuwe of twijfelachtige spelers staan op "te keuren".</summary>
public enum PlayerStatus { Review, Approved, Rejected }

public record PlayerListItem(
    int Id, string Name, PlayerStatus Status, string Country, string Competition, string Era, int Difficulty,
    List<string> Tags, int Sources, DateOnly? CheckedAt, int TimesUsed, DateOnly? LastUsed, string? ReviewNote,
    // De peildatum is te oud (QuestionRules.IsStale): de speler speelt niet tot hij bijgewerkt is.
    bool Stale = false, DateOnly? AsOf = null);

/// <summary>
/// Een speler in het admin-paneel. <paramref name="InPlay"/>: waar de speler nu in het spel zit ("de daily van vandaag",
/// "de special …"), of null. Aanpassen mag, maar de lopende vraag verandert mee: het paneel vraagt dan bevestiging.
/// </summary>
public record PlayerEdit(
    int Id, string Name, List<string> Answers, string Country, string Competition, string Era, int Difficulty,
    List<string> Hints, List<string> Sources, List<string> Tags, PlayerStatus Status, string? ReviewNote,
    DateOnly? CheckedAt, string? UpdatedBy, int TimesUsed, string? InPlay = null,
    // Peildatum van tijdgevoelige tips (QuestionRules.MaxAgeDays); null = tijdloos.
    DateOnly? AsOf = null);

public record PlayerCounts(int Review, int Approved, int Rejected);

// ---------- Leden ----------

/// <summary>Hoeveel spelers er geregistreerd zijn en hoeveel er de laatste 24 uur en 7 dagen online waren.</summary>
public record UserCounts(int Total, int ActiveDay, int ActiveWeek);

/// <summary>
/// Een geregistreerde speler in het admin-paneel. LastSeenAt (UTC) is null als die nog nooit gezien is.
/// HasPassword/HasGoogle: hoe de speler aanmeldt. Een admin kan je niet verwijderen.
/// </summary>
public record AdminUserItem(string UserName, string? AvatarId, DateTime CreatedAt, DateTime? LastSeenAt, DateTime? DeletionRequestedAt = null,
    string? Email = null, bool HasPassword = false, bool HasGoogle = false, bool IsAdmin = false);

/// <summary>Startscherm van het admin-paneel: wat vraagt aandacht?</summary>
public record AdminDashboard(
    PlayerCounts Players, int NewFeedback, int OpenFeedback,
    List<SpecialAdminItem> ActiveSpecials, List<SpecialAdminItem> UpcomingSpecials,
    Dictionary<string, int> TagCounts, int DailyDaysLeft, UserCounts Users);

/// <summary>Thema's om spelers te groeperen, o.a. voor specials.</summary>
public static class PlayerTags
{
    public static readonly (string Key, string Label)[] All =
    [
        ("champions-league", "Champions League-winnaar"),
        ("gouden-schoen", "Gouden Schoen-winnaar"),
        ("ballon-dor", "Ballon d'Or-winnaar"),
        ("rode-duivels", "Rode Duivel"),
        // Vrouwenvoetbal: in de daily hoogstens één zo'n vraag per dag (QuestionRules.MaxVrouwenPerDay).
        ("vrouwen", "Vrouwenvoetbal"),
        ("red-flames", "Red Flame"),
        ("kerst", "Geboren rond Kerstmis (24–26/12)"),
        ("nieuwjaar", "Geboren op oudjaar/nieuwjaar"),
        ("halloween", "Geboren op Halloween (31/10)"),
        // De kamers van het Spookhuis (Halloween Special, zie Spookhuis): enkel op vragen, naast de tag halloween.
        ("spookgoal", "Spookhuis: spookgoals"),
        ("vloek", "Spookhuis: vervloekingen"),
        ("duivels", "Spookhuis: duivels"),
        ("monster", "Spookhuis: monsters"),
        ("remontade", "Spookhuis: uit de dood opgestaan"),
        ("sinterklaas", "Geboren rond Sinterklaas (5–6/12)"),
        ("anderlecht", "Speelde bij Anderlecht"),
        ("club-brugge", "Speelde bij Club Brugge"),
        ("standard", "Speelde bij Standard"),
        ("genk", "Speelde bij Genk"),
        ("psv", "Speelde bij PSV"),
        ("oranje", "Nederlander"),
        ("legende", "Legende (klassieker)"),
        ("wk", "WK-geschiedenis"),
        ("familie", "Voetbalfamilie (vader/zoon, broers)"),
        ("curiosa", "Curiosa en blunders (1 april)"),
        ("beker-van-belgie", "Beker van België (Croky Cup)"),
        // Persoonsspecials: de hoofdfiguur, de vragen over hem en zijn ploegmaats.
        ("maradona", "Maradona-special"),
        ("pele", "Pelé-special"),
        ("messi", "Messi-special"),
        ("pfaff", "Pfaff-special"),
        ("lukaku", "Lukaku-special"),
        ("de-bruyne", "De Bruyne-special"),
        ("deschacht", "Deschacht-special"),
        ("stijnen", "Stijnen-special"),
        ("propere-handen", "Propere Handen-special"),
        // Feestdagspecials per land (Nederland gebruikt "oranje").
        ("belgie", "Belgisch voetbal"),
        ("frankrijk", "Frans voetbal"),
        ("spanje", "Spaans voetbal"),
        ("italie", "Italiaans voetbal"),
        ("duitsland", "Duits voetbal"),
        ("turkije", "Turks voetbal"),
        ("portugal", "Portugees voetbal"),
        ("verenigd-koninkrijk", "Brits voetbal"),
        // Competities (o.a. de kaarten van de kaartdag).
        ("jupiler-pro-league", "Jupiler Pro League"),
        ("challenger-pro-league", "Challenger Pro League"),
        ("premier-league", "Premier League"),
        ("ligue-1", "Ligue 1"),
        ("serie-a", "Serie A"),
        ("la-liga", "LaLiga"),
        ("bundesliga", "Bundesliga"),
        ("eredivisie", "Eredivisie"),
    ];

    /// <summary>Een special kan meerdere thema's combineren, bv. "anderlecht,club-brugge" voor de topper.</summary>
    public static List<string> Split(string? tags) =>
        (tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct().ToList();

    public static string? Join(IEnumerable<string> tags) => tags.Distinct().ToList() is { Count: > 0 } list ? string.Join(",", list) : null;

    /// <summary>Heeft een speler of vraag minstens één van de thema's?</summary>
    public static bool Any(IEnumerable<string> itemTags, string? tags) => Split(tags) is var wanted && itemTags.Any(wanted.Contains);

    public static string Label(string key) => All.FirstOrDefault(t => t.Key == key).Label ?? key;
}

/// <summary>Controles voor een speler: wat moet kloppen voor hij in de quiz mag.</summary>
public static class PlayerValidation
{
    public static List<string> Problems(PlayerEdit p, bool forApproval)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(p.Name)) problems.Add("Geef een naam.");
        if (p.Hints.Count != GameRules.HintCount || p.Hints.Any(string.IsNullOrWhiteSpace))
            problems.Add($"Er zijn exact {GameRules.HintCount} tips nodig.");

        var nameParts = Normalize(p.Name).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 3).ToList();
        for (var i = 0; i < p.Hints.Count; i++)
        {
            var hint = Normalize(p.Hints[i]);
            var leak = nameParts.FirstOrDefault(w => $" {hint} ".Contains($" {w} "));
            if (leak is not null) problems.Add($"Tip {i + 1} verklapt de naam (\"{leak}\").");
            if (p.Hints[i].Length > 160) problems.Add($"Tip {i + 1} is te lang (max. 160 tekens).");
        }

        if (forApproval && p.Sources.Count(s => Uri.TryCreate(s, UriKind.Absolute, out var u) && u.Scheme is "http" or "https") == 0)
            problems.Add("Voeg minstens één bron (URL) toe voor je goedkeurt.");
        return problems;
    }

    private static string Normalize(string s)
    {
        var d = s.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        var chars = d.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .Select(c => char.IsLetterOrDigit(c) ? c : ' ');
        return new string(chars.ToArray());
    }
}

// ---------- Specials ----------

/// <summary>Een affiche: twee ploegen met hun kleuren, getoond als wedstrijdbanner.</summary>
public record Affiche(string Home, string HomeColor, string Away, string AwayColor);

/// <summary>
/// Sjabloon voor een special. Tag kan meerdere thema's bevatten ("anderlecht,club-brugge").
/// Types: de vraagtypes die het sjabloon voorstelt (null = alles behalve de opstelling).
/// </summary>
public record SpecialTemplate(string Theme, string Name, string Icon, string Description, string? Tag, int? Month, int? Day,
    List<QuestionType>? Types = null, Affiche? Affiche = null);

public static class SpecialTemplates
{
    private static readonly List<QuestionType> PlayerRounds = [QuestionType.WieBenIk, QuestionType.Kluts, QuestionType.Counter];

    /// <summary>Themaspecials: de spelersrondes plus de vraagtypes waarvoor de vragenbank themavragen heeft.</summary>
    private static readonly List<QuestionType> ThemedRounds =
        [QuestionType.WieBenIk, QuestionType.Kluts, QuestionType.Snelvuur, QuestionType.NietBij, QuestionType.Jaar, QuestionType.Emoji];

    /// <summary>Persoonsspecials: de ploegmaats in de spelersrondes, de vragen over de hoofdfiguur in de andere types.</summary>
    private static readonly List<QuestionType> PersonRounds =
    [
        QuestionType.WieBenIk, QuestionType.Kluts, QuestionType.Counter,
        QuestionType.Snelvuur, QuestionType.Jaar, QuestionType.NietBij, QuestionType.Opstelling,
    ];

    public static readonly List<SpecialTemplate> All =
    [
        // Affiches
        new("topper", "De Topper: Anderlecht – Club Brugge", "flame", "Paars-wit tegen blauw-zwart. Ken jij de spelers van beide kampen?",
            "anderlecht,club-brugge", null, null, PlayerRounds, new("Anderlecht", "#5b2a86", "Club Brugge", "#1f4fa3")),
        new("clasico", "Clasico: Standard – Anderlecht", "sword", "De Clasico van het Belgische voetbal: Sclessin tegen het Lotto Park.",
            "standard,anderlecht", null, null, PlayerRounds, new("Standard", "#d81f26", "Anderlecht", "#5b2a86")),
        new("lage-landen", "Derby der Lage Landen: België – Nederland", "flag-banner", "Rode Duivels tegen Oranje: wie kent zijn buren het best?",
            "rode-duivels,oranje", null, null, [.. PlayerRounds, QuestionType.Rugnummer, QuestionType.Mannetje], new("België", "#d81f26", "Nederland", "#f36c21")),

        // Thema's
        new("rode-duivels", "Rode Duivels Special", "heart", "Alles over onze nationale ploeg: van Mexico '86 tot de gouden generatie.",
            "rode-duivels", null, null,
            [QuestionType.WieBenIk, QuestionType.Emoji, QuestionType.Rugnummer, QuestionType.Mannetje, QuestionType.Kluts, QuestionType.Counter]),
        new("legendes", "Legendes Special", "bank", "Den dezen van vroeger: de grootste namen uit de voetbalgeschiedenis.",
            "legende", null, null, [QuestionType.WieBenIk, QuestionType.Carriere, QuestionType.Jaar, QuestionType.Mannetje, QuestionType.Kluts]),
        new("croky-cup", "Croky Cup Special", "trophy", "Bekervoetbal! Van Lierse in '99 tot Union in 2026: ken jij de finales van de Beker van België?",
            "beker-van-belgie", null, null,
            [QuestionType.Opstelling, QuestionType.Snelvuur, QuestionType.NietBij, QuestionType.Jaar, QuestionType.WieBenIk]),
        new("deadline-day", "Transfer Deadline Day", "alarm", "De transfermarkt sluit! Raad de spraakmakendste transfers en carrières.",
            null, 9, 1, [QuestionType.Wissel, QuestionType.Carriere]),

        new("champions-league", "Champions League Special", "star", "Speeldag in de Champions League: raad de winnaars van de grootste beker.", "champions-league", null, null),
        new("kerst", "Christmas Special", "tree-evergreen", "Boxing Day, kerstmatchen en voetballers die met Kerstmis jarig zijn.", "kerst", 12, 25, ThemedRounds),
        new("nieuwjaar", "New Year Special", "champagne", "Nieuwjaarsmatchen, de wintermercato en voetballers die op oudjaar of nieuwjaar geboren zijn.",
            "nieuwjaar", 1, 1, ThemedRounds),
        new("halloween", "Halloween Special", "ghost",
            "Welkom in het Spookhuis: spookgoals, vervloekingen, duivels, monsters, remontades en wie op Halloween jarig is. Durf jij alle kamers door?",
            "halloween", 10, 31, ThemedRounds),
        new("sinterklaas", "Sinterklaas Special", "gift", "Cadeaugoals, Spaans voetbal en voetballers die rond Sinterklaas jarig zijn.", "sinterklaas", 12, 6, ThemedRounds),
        new("gouden-schoen", "Gouden Schoen Special", "sneaker", "Op de avond van de Gouden Schoen: alle winnaars.", "gouden-schoen", null, null),
        new("ballon-dor", "Ballon d'Or Special", "soccer-ball", "Op de avond van de Gouden Bal: vul de lijst van alle winnaars aan.",
            "ballon-dor", null, null, [QuestionType.Lijst]),
        new("wk", "WK Special", "globe", "Van Mexico '70 tot Noord-Amerika 2026: finales, helden en drama op het wereldkampioenschap.", "wk", null, null,
            [.. ThemedRounds, QuestionType.Opstelling]),
        new("vaderdag", "Vaderdag Special", "users", "Vaders, zonen en broers: de grootste voetbalfamilies.", "familie", null, null, ThemedRounds),
        new("1-april", "1 april Special", "mask-happy", "Geen grap: de gekste momenten, blunders en curiosa uit de voetbalgeschiedenis.", "curiosa", 4, 1,
            [QuestionType.Snelvuur, QuestionType.NietBij, QuestionType.Jaar, QuestionType.Emoji]),

        // Persoonsspecials op de verjaardag: vragen over de hoofdfiguur, plus zijn ploegmaats voor de spelersrondes.
        new("maradona", "Maradona Special", "hand", "El Pibe de Oro: de Hand van God, Napoli en de ploegmaats van Diego.",
            "maradona", 10, 30, [.. PersonRounds, QuestionType.Emoji]),
        new("pele", "Pelé Special", "crown", "O Rei: drie wereldtitels, Santos, de Cosmos en de ploegmaats van de Koning.",
            "pele", 10, 23, [.. PersonRounds, QuestionType.Emoji]),
        new("messi", "Messi Special", "shooting-star", "Van het servetcontract bij Barcelona tot de wereldtitel: alles over Lionel Messi.", "messi", 6, 24, PersonRounds),
        new("pfaff", "Pfaff Special", "hand-palm", "Beveren, Bayern, Mexico '86 en 'De Pfaffs': een quiz rond Jean-Marie Pfaff.", "pfaff", 12, 4, PersonRounds),
        new("lukaku", "Lukaku Special", "hand-fist", "De recordschutter van de Rode Duivels: zijn goals, zijn clubs en zijn ploegmaats.", "lukaku", 5, 13, PersonRounds),
        new("de-bruyne", "De Bruyne Special", "target", "Van Genk tot Napoli: alles over Kevin De Bruyne en zijn ploegmaats.", "de-bruyne", 6, 28, PersonRounds),
        new("deschacht", "Deschacht Special", "heart", "Meer dan 600 wedstrijden voor Anderlecht: een quiz rond Olivier Deschacht.", "deschacht", 2, 16, PersonRounds),
        new("stijnen", "Stijnen Special", "shield", "Doelman van Club Brugge en de Rode Duivels, later trainer van Patro Eisden: Stijn Stijnen.",
            "stijnen", 4, 7, [QuestionType.WieBenIk, QuestionType.Kluts, QuestionType.Counter, QuestionType.Snelvuur, QuestionType.Jaar, QuestionType.NietBij]),
        new("propere-handen", "Propere Handen Special", "scales", "Op 10 oktober 2018 begon het grootste gerechtelijk onderzoek naar het Belgische profvoetbal.",
            "propere-handen", 10, 10, [QuestionType.Snelvuur, QuestionType.Jaar, QuestionType.NietBij]),

        // Nationale feestdagen: de spelers van dat land en vragen over zijn voetbal.
        new("feestdag-belgie", "Nationale Feestdag: België", "flag", "21 juli: de Rode Duivels, onze competitie en de grote Europese avonden van onze clubs.",
            "belgie,rode-duivels", 7, 21, PersonRounds),
        new("feestdag-frankrijk", "Quatorze Juillet: Frankrijk", "flag", "14 juli: Les Bleus, de Ligue 1 en de Franse wereldtitels.", "frankrijk", 7, 14, PersonRounds),
        new("feestdag-spanje", "Fiesta Nacional: Spanje", "flag", "12 oktober: La Roja, La Liga en de gouden jaren van het Spaanse voetbal.", "spanje", 10, 12, PersonRounds),
        new("feestdag-italie", "Festa della Repubblica: Italië", "flag", "2 juni: de Azzurri, de Serie A en vier wereldtitels.", "italie", 6, 2, PersonRounds),
        new("feestdag-duitsland", "Tag der Deutschen Einheit: Duitsland", "flag", "3 oktober: de Mannschaft, de Bundesliga en vier wereldtitels.", "duitsland", 10, 3, PersonRounds),
        new("feestdag-nederland", "Koningsdag: Nederland", "flag", "27 april: Oranje, de Eredivisie en het totaalvoetbal van onze noorderburen.", "oranje", 4, 27, PersonRounds),
        new("feestdag-turkije", "Dag van de Republiek: Turkije", "flag", "29 oktober: de Turkse nationale ploeg, de Süper Lig en de Istanbul-derby's.", "turkije", 10, 29, PersonRounds),
        new("feestdag-portugal", "Dia de Portugal", "flag", "10 juni: de Seleção, Benfica, Porto en Sporting, en natuurlijk Cristiano Ronaldo.", "portugal", 6, 10, PersonRounds),

        new("custom", "Eigen special", "sparkle", "", null, null, null),
    ];

    public static SpecialTemplate? Find(string? theme) => All.FirstOrDefault(t => t.Theme == theme);
}

/// <summary>
/// De iconen waaruit de admin kiest voor een special: namen van lijniconen in de client (Shared/Icon.razor), geen emoji.
/// Alle iconen van de sjablonen staan erbij. Een ander icoon wordt bij het opslaan <see cref="Default"/>.
/// </summary>
public static class SpecialIcons
{
    public const string Default = "sparkle";

    public static readonly List<string> All =
    [
        Default, "star", "shooting-star", "trophy", "medal", "crown", "soccer-ball", "sneaker", "t-shirt", "target",
        "flame", "lightning", "sword", "shield", "scales", "hand", "hand-palm", "hand-fist", "heart", "users",
        "flag", "flag-banner", "globe", "bank", "alarm", "calendar-blank", "confetti", "gift", "champagne",
        "tree-evergreen", "ghost", "mask-happy",
    ];

    public static string Normalize(string? icon) => icon?.Trim() is { } name && All.Contains(name) ? name : Default;
}

public record SpecialEdit(
    int Id, string Theme, string Name, string Icon, string Description,
    DateOnly StartDate, DateOnly EndDate, string? Tag, List<int> PlayerIds, List<QuestionType>? Types = null,
    // Kaart: het land van de kaart (ISO-code); null = willekeurig.
    string? KaartCountry = null);

public record SpecialAdminItem(
    int Id, string Theme, string Name, string Icon, DateOnly StartDate, DateOnly EndDate, string? Tag,
    int PoolSize, bool Locked, int Participants, List<QuestionType>? Types = null);

/// <summary>
/// Een special zoals spelers hem zien. StartsToday: vandaag (Belgische datum, bepaald door de server) is de startdag,
/// dan staat hij op Home bovenaan. DaysLeft: bij een lopende special het aantal dagen na vandaag (0 = enkel nog vandaag).
/// QuestionCount: zoveel vragen telt de reeks (een mix met opstelling of counter heeft er minder dan 10).
/// Started: je opende al minstens één vraag, ook als die nog niet beantwoord is.
/// StartsIn: bij een komende special het aantal dagen tot de start (1 = morgen).
/// </summary>
public record SpecialSummary(
    int Id, string Name, string Icon, string Description, DateOnly StartDate, DateOnly EndDate,
    bool IsActive, bool IsUpcoming, int? MyPoints, int Answered, string? WinnerName, string? Theme = null, double Difficulty = 0,
    bool StartsToday = false, int DaysLeft = 0, int QuestionCount = 0, bool Started = false, int StartsIn = 0)
{
    /// <summary>Alle vragen van de reeks beantwoord.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool Finished => QuestionCount > 0 && Answered >= QuestionCount;

    /// <summary>De affiche van het sjabloon (bv. Anderlecht – Club Brugge), of null.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public Affiche? Affiche => SpecialTemplates.Find(Theme)?.Affiche;
}

// ---------- Badges, bekers, spelersprofiel ----------

public enum BadgeTier { Brons, Zilver, Goud }

/// <summary><paramref name="Start"/>: de beginwaarde van de voortgang voor iedereen (level 1, rating 1000), anders 0.</summary>
public record BadgeState(string Id, string Icon, string Name, string Description, BadgeTier Tier, bool Earned, string? Progress, int Start = 0);

/// <summary>Month = top 3 van het maandklassement (Daily/Online bleven voor oude gegevens); Special = een gewonnen special.</summary>
public enum TrophyKind { Daily, Special, Month }

/// <summary>
/// Een prijs in de prijzenkast (backlog 061). Het maandpodium is een beker: een gouden, zilveren of bronzen bal.
/// Een gewonnen special is géén beker maar een vaantje, met het icoon en de laatste dag van de special.
/// </summary>
public record Trophy(TrophyKind Kind, string Season, int Place, int Points, string? Icon = null, DateOnly? Date = null)
{
    /// <summary>Hoort bij de bekers (de ballen van het maandpodium); false = een vaantje.</summary>
    public bool IsCup => Kind != TrophyKind.Special;
}

public record HeadToHead(
    int DailyDaysTogether, int MyDailyWins, int TheirDailyWins, int DailyDraws,
    int MatchesTogether, int MyMatchWins, int TheirMatchWins);

public record PublicProfile(
    string UserName, string? AvatarId, LevelInfo Level, DateOnly MemberSince, bool IsMe,
    int DaysPlayed, int DaysWon, int BestDay, int Rating, int MatchesWon,
    List<BadgeState> Badges, List<Trophy> Trophies, HeadToHead? VersusMe,
    // Hoeveel dagen de speler op het einde van de dag eerste stond in all-time.
    int DaysTopAllTime = 0);

// ---------- Vragenbank en weekplanning ----------

public record QuizItemListItem(
    int Id, QuestionType Type, string Label, string Answer, PlayerStatus Status, int Difficulty, List<string> Tags,
    int Sources, DateOnly? CheckedAt, int TimesUsed, DateOnly? LastUsed, string? ReviewNote,
    // De peildatum is te oud (QuestionRules.IsStale): de vraag speelt niet tot ze bijgewerkt is.
    bool Stale = false, DateOnly? AsOf = null);

/// <summary>
/// Een vraag uit de vragenbank. Data is de inhoud als JSON (formaat per type, zie QuestionTypes.cs).
/// <paramref name="InPlay"/>: zoals bij <see cref="PlayerEdit"/>, waar de vraag nu in het spel zit, of null.
/// </summary>
public record QuizItemEdit(
    int Id, QuestionType Type, string Data, int Difficulty, List<string> Sources, List<string> Tags,
    PlayerStatus Status, string? ReviewNote, DateOnly? CheckedAt, string? UpdatedBy, int TimesUsed, string? InPlay = null,
    // Peildatum van tijdgevoelige inhoud (QuestionRules.MaxAgeDays); null = tijdloos. Bij een spelersfiche die van het fiche.
    DateOnly? AsOf = null,
    // Wanneer de vraag het laatst in een daily zat, en (QuestionRules.CanPin) op welke komende dagen ze vastgezet is.
    DateOnly? LastUsed = null, List<DateOnly>? PinnedOn = null);

/// <summary>Close-up: de afmetingen van een foto en de adressen van zijn stappen (1 = het wazigst).</summary>
public record CloseUpPreview(int Width, int Height, List<string> Steps);

/// <summary>
/// Een weekdag: één type, of een mix als Mix twee of meer types bevat. KaartCountry: bij een kaartdag het land van de kaart
/// (ISO-code, zie <see cref="KaartProjection.Landen"/>); null = willekeurig.
/// </summary>
public record ScheduleDay(DayOfWeek Day, QuestionType Type, List<QuestionType>? Mix = null, string? KaartCountry = null)
{
    [System.Text.Json.Serialization.JsonIgnore] public bool IsMix => Mix is { Count: > 1 };

    /// <summary>De geplande types: de mix, of enkel Type.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public List<QuestionType> Planned => IsMix ? Mix! : [Type];
}

/// <summary>Hoeveel goedgekeurde vragen er per type klaarliggen.</summary>
public record TypeStock(QuestionType Type, int Approved, int Review, int NeverUsed, int WeeksLeft, int PerWeek = 0);

/// <summary>
/// Disabled: types die de admin uitgeschakeld heeft. KaartMaps: per land (ISO-code) hoeveel goedgekeurde kaarten er zijn,
/// voor de keuze van het land bij een kaartdag of kaartspecial.
/// </summary>
public record ScheduleOverview(List<ScheduleDay> Days, List<TypeStock> Stock, List<QuestionType>? Disabled = null,
    Dictionary<string, int>? KaartMaps = null, List<DailyPinInfo>? Pins = null);

/// <summary>
/// Een vraag die de admin vastzette als daily van een datum (zie <see cref="QuestionRules.CanPin"/>). Started: de daily van die
/// dag is al aangemaakt, de keuze ligt vast. Problem: waarom ze niet zal spelen (niet goedgekeurd, verouderd), anders null.
/// </summary>
public record DailyPinInfo(DateOnly Date, int QuizItemId, QuestionType Type, string Label, bool Started, string CreatedBy,
    string? Problem = null);

public record DailyPinRequest(DateOnly Date, int QuizItemId);
