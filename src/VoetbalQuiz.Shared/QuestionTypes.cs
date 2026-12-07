namespace VoetbalQuiz.Shared;

public enum QuestionType { WieBenIk, Snelvuur, Carriere, NietBij, Jaar, Emoji, Opstelling, Wissel, Rugnummer, Mannetje, Kluts, Counter, Volgorde, Krant, Detective, Kaart, Lijst, Fiche, Makelaar, CloseUp, Gat, Eindstand, Weegschaal, Koppelen, Groepschat }

/// <summary>
/// Vaste eigenschappen per vraagtype. Een dag is altijd maximaal 1000 punten waard.
/// FromPlayers: de vragen komen uit de spelersdatabase (zoals "Wie ben ik?"), niet uit de vragenbank.
/// Alone: een solo-type. Het vult in zijn eentje de hele dag, met één of meer vragen (De Zondag: 4 × 250, Detectivedag:
/// 4 × 250, Kaart: 2 × 500). Zo'n type komt nooit in een mix (<see cref="QuestionTypes.Mix(IEnumerable{QuestionType})"/> laat
/// het vallen zodra er een ander type bij is, en het admin-paneel weigert de combinatie), niet online, niet in de badge
/// Allrounder en niet in de "100 punten"-statistieken. XP: zijn vragen tellen samen als een volle dag en zijn deelpunten tellen mee.
/// </summary>
public record QuestionTypeInfo(
    QuestionType Type, string Name, string Icon, string HowTo, int PerDay, int MaxPoints, string FileName, bool FromPlayers = false,
    bool Alone = false);

public static class QuestionTypes
{
    public static readonly List<QuestionTypeInfo> All =
    [
        new(QuestionType.WieBenIk, "Wie ben ik?", "question", "Een speler beschrijft zichzelf in 5 tips. Typ zijn naam.", 10, 100, "", FromPlayers: true),
        new(QuestionType.Snelvuur, "Snelvuur", "lightning", $"Kies het juiste antwoord uit 4. Je hebt {(int)QuestionRules.SnelvuurSeconds} seconden.", 10, 100, "snelvuur"),
        new(QuestionType.Carriere, "Carrièrepad", "path", "De clubs verschijnen één voor één. Wie is de speler?", 10, 100, "carriere"),
        new(QuestionType.NietBij, "Wie hoort er niet bij?", "puzzle-piece", $"Tik op de vreemde eend. Je hebt {(int)QuestionRules.NietBijSeconds} seconden.", 10, 100, "niet-bij"),
        new(QuestionType.Jaar, "Raad het jaar", "calendar-dots", "Kies het jaartal. Hoe dichter, hoe meer punten.", 10, 100, "jaar"),
        new(QuestionType.Emoji, "Emoji-raadsel", "smiley", "Welke speler of club zit er in deze emoji's?", 10, 100, "emoji"),
        new(QuestionType.Opstelling, "Opstelling", "strategy", "Vul de ontbrekende spelers van een bekende basiself aan.", 5, 200, "opstelling"),
        new(QuestionType.Wissel, "Wissel", "arrows-left-right", "Een spraakmakende transfer, feit per feit. Wie maakte de overstap?", 10, 100, "wissel"),
        new(QuestionType.Rugnummer, "Rugnummer", "t-shirt", "Een rugnummer, dan positie, land en club. Wie droeg dit shirt?", 10, 100, "rugnummer"),
        new(QuestionType.Mannetje, "Mannetje", "user", "Van zwart silhouet tot volledig mannetje. Herken jij de speler?", 10, 100, "mannetje"),
        new(QuestionType.Kluts, "Kluts in de zestien", "text-aa", "De letters van een naam liggen door elkaar. Om de paar seconden valt er één juist.", 10, 100, "", FromPlayers: true),
        new(QuestionType.Counter, "Counter", "person-simple-run", $"Zoveel mogelijk van {QuestionRules.CounterPlayers} spelers in {(int)QuestionRules.CounterSeconds} seconden, met één tip per speler. Raden of doorspelen!",
            QuestionRules.CounterPerDay, QuestionRules.CounterPlayers * QuestionRules.CounterPointsPerPlayer, "", FromPlayers: true),
        new(QuestionType.Volgorde, "Op volgorde", "list-numbers", "Tik de kaartjes aan in de juiste volgorde. Hoe dichter, hoe meer punten.", 10, 100, "volgorde"),
        new(QuestionType.Krant, "De Zondag", "newspaper", "Elke zondag vier krantenartikels met elk drie gaten. Tik op een gat en vul het in, in de volgorde die je wil.", 4, 250, "krant",
            Alone: true),
        new(QuestionType.Detective, "Detectivedag", "detective", "Wie is de dader? Open de getuigen één voor één, schrap verdachten en wijs de dader aan. Vier zaken per dag: hoe minder getuigen, hoe meer punten.",
            4, 250, "detective", Alone: true),
        new(QuestionType.Kaart, "Kaart", "map-trifold",
            $"Twee delen op dezelfde kaart van een land: eerst kies je bij elke speld de club, daarna bij elke club het stadion. " +
            $"Per deel {QuestionRules.KaartPins} spelden, {(int)QuestionRules.KaartSeconds} seconden en " +
            $"{QuestionRules.KaartPointsPerPin} punten per speld.",
            QuestionRules.KaartParts, QuestionRules.KaartPartPoints, "kaart", Alone: true),
        new(QuestionType.Lijst, "Lijst", "clipboard-text",
            $"Vul een hele lijst aan, bv. alle winnaars van een prijs. Eén naam vult al zijn jaren en telt als één juist antwoord. " +
            $"Je hebt {(int)QuestionRules.LijstShortSeconds / 60} minuten voor een korte lijst (tot {QuestionRules.LijstShortNames} namen), " +
            $"anders {(int)QuestionRules.LijstSeconds / 60} minuten.",
            1, QuestionTypes.DayMaxPoints, "lijst", Alone: true),
        new(QuestionType.Fiche, "Spelersfiche", "identification-card",
            "Een fiche zonder naam: lengte, geboortejaar en positie staan meteen open, daarna klappen interlands, land en club één voor één open. Een foute naam opent het volgende veld.",
            10, 100, "fiche"),
        new(QuestionType.Makelaar, "De Makelaar", "handshake",
            $"Deadline day: {QuestionRules.MakelaarCalls} clubs bellen met hun eisen. Tik de speler uit je portefeuille die erin past; " +
            $"elke speler verkoop je maar één keer. {QuestionRules.MakelaarDealPoints} punten per deal, plus commissie voor de tijd die overblijft.",
            QuestionRules.MakelaarPerDay, QuestionRules.MakelaarDealPoints * QuestionRules.MakelaarCalls + QuestionRules.MakelaarCommission, "makelaar"),
        new(QuestionType.CloseUp, "Close-up", "magnifying-glass",
            "Een wazige foto die om de paar seconden scherper wordt. Herken jij de speler of het stadion?", 10, 100, "close-up"),
        new(QuestionType.Gat, "Het Gat", "crosshair",
            $"Een carrière met één gat. Typ de club die ontbreekt, of vraag {QuestionRules.GatChoices} keuzes voor de helft van de punten. " +
            $"Je hebt {(int)QuestionRules.GatSeconds} seconden.",
            10, 100, ""),
        new(QuestionType.Eindstand, "Eindstand", "ranking",
            $"Een eindklassement met één gat. Typ de ploeg die ontbreekt, of vraag {QuestionRules.GatChoices} keuzes voor de helft van de punten. " +
            $"Je hebt {(int)QuestionRules.EindstandSeconds} seconden.",
            10, 100, "eindstand"),
        new(QuestionType.Weegschaal, "De Weegschaal", "scales",
            $"{QuestionRules.WeegschaalScales} weegschalen met links en rechts een paar spelers. Tik de kant die samen het zwaarst weegt: " +
            "de meeste interlands, goals, wedstrijden of de hoogste transfersom. Sneller = meer.",
            10, 100, "weegschaal"),
        new(QuestionType.Koppelen, "Koppelen", "link",
            $"{QuestionRules.KoppelenRounds} rondes met elk {QuestionRules.KoppelenPairs} kaartjes links en rechts. Tik er een links en een rechts aan " +
            $"om ze te koppelen. {QuestionRules.KoppelenPointsPerPair} punten per juiste koppeling, sneller = meer. " +
            $"Je hebt {(int)QuestionRules.KoppelenSeconds} seconden per ronde.",
            QuestionRules.KoppelenRounds, QuestionRules.KoppelenPairs * QuestionRules.KoppelenPointsPerPair, "koppelen", Alone: true),
        new(QuestionType.Groepschat, "De Groepschat", "chat-circle",
            $"Lees mee in de groepschat van een ploeg. Om de {(int)QuestionRules.GroepschatStepSeconds} seconden komt er een bericht bij. " +
            "Welke ploeg is dit? Hoe sneller, hoe meer punten.",
            10, 100, "groepschat"),
    ];

    public static QuestionTypeInfo Get(QuestionType type) => All.First(t => t.Type == type);

    /// <summary>
    /// Uit welke vragenbank een type zijn vragen haalt: meestal zijn eigen, maar Het Gat speelt de carrièrepaden
    /// (<see cref="CarriereData"/>) en heeft daarom geen eigen bestand.
    /// </summary>
    public static QuestionType Bank(QuestionType type) => type == QuestionType.Gat ? QuestionType.Carriere : type;

    /// <summary>
    /// Hoeveel spelers of vragen uit de bank <paramref name="questions"/> vragen van dit type nodig hebben: een counter
    /// vraagt <see cref="QuestionRules.CounterPlayers"/> spelers per vraag, de twee delen van een kaartdag delen één kaart.
    /// </summary>
    public static int ItemsFor(QuestionType type, int questions) => type switch
    {
        QuestionType.Counter => questions * QuestionRules.CounterPlayers,
        QuestionType.Kaart => (questions + QuestionRules.KaartParts - 1) / QuestionRules.KaartParts,
        // De Weegschaal: een maatstaf geeft telkens andere weegschalen, dus hij mag meer dan één vraag dragen.
        QuestionType.Weegschaal => (questions + QuestionRules.WeegschaalPerMaatstaf - 1) / QuestionRules.WeegschaalPerMaatstaf,
        // Koppelen: een thema trekt per ronde andere paren, dus het mag ook meer dan één ronde dragen.
        QuestionType.Koppelen => (questions + QuestionRules.KoppelenPerThema - 1) / QuestionRules.KoppelenPerThema,
        _ => questions,
    };

    /// <summary>
    /// De solo-regel voor de weekplanning en de specials: een type met <see cref="QuestionTypeInfo.Alone"/> staat altijd
    /// alleen. Geeft de foutmelding voor het admin-paneel, of null als de keuze klopt. Komt er toch een combinatie binnen
    /// (oude data), dan valt het solo-type weg (zie <see cref="Playable"/>).
    /// </summary>
    public static string? AloneProblem(IEnumerable<QuestionType> types)
    {
        var list = types.Distinct().ToList();
        return list.Count > 1 && list.Where(t => Get(t).Alone).ToList() is [var alone, ..]
            ? $"{Get(alone).Name} is een dag op zich: combineer het niet met andere vraagtypes."
            : null;
    }

    /// <summary>
    /// Kan de admin dit type als dag in de weekplanning kiezen? Gewone types wel, en van de solo-types de kaart (de
    /// eigenaar kiest per kaartdag een land), de Detectivedag (vier zaken) en Koppelen (vier rondes). De Zondag staat vast op
    /// zondag (<see cref="ZondagDay"/>).
    /// </summary>
    public static bool InWeekPlanning(QuestionType type) =>
        !Get(type).Alone || type is QuestionType.Kaart or QuestionType.Detective or QuestionType.Koppelen;

    /// <summary>
    /// "Gespeelde vragen" voor de XP: een vraag telt als één, maar de vragen van een solo-type tellen samen als een volle
    /// dag (<see cref="GameRules.QuestionsPerDay"/>): elk artikel van De Zondag (4) telt 2,5, elke zaak van de Detectivedag (4) ook 2,5, elk deel
    /// van de kaart (2) 5. Een kommagetal: de som wordt pas op het einde afgerond (zie ResultsService).
    /// </summary>
    public static double PlayedWeight(QuestionType type) =>
        Get(type) is { Alone: true } info ? (double)GameRules.QuestionsPerDay / Math.Max(1, info.PerDay) : 1;

    /// <summary>
    /// Hoeveel vragen van elk type een mix krijgt: om beurten één vraag per type, zolang de dag onder
    /// 1000 punten en 10 vragen blijft, en nooit meer vragen van een type dan zijn <see cref="QuestionTypeInfo.PerDay"/>.
    /// Een opstelling (200 punten) telt dus voor twee gewone vragen.
    /// Een solo-type vult de dag alleen: het valt weg zodra er een ander type bij is (<see cref="Playable"/>).
    /// </summary>
    public static Dictionary<QuestionType, int> Mix(IEnumerable<QuestionType> types)
    {
        var list = Playable(types);
        var mix = list.ToDictionary(t => t, _ => 0);
        int points = 0, count = 0;
        for (var added = true; added;)
        {
            added = false;
            foreach (var t in list)
            {
                var max = Get(t).MaxPoints;
                if (count >= GameRules.QuestionsPerDay || points + max > DayMaxPoints || mix[t] >= Get(t).PerDay) continue;
                mix[t]++;
                points += max;
                count++;
                added = true;
            }
        }
        return mix.Where(m => m.Value > 0).ToDictionary(m => m.Key, m => m.Value);
    }

    /// <summary>
    /// Een mix met een vast aantal vragen (een online partijtje): om beurten één vraag per type,
    /// zonder puntenplafond want online telt niet voor de daglimiet.
    /// </summary>
    public static Dictionary<QuestionType, int> Mix(IEnumerable<QuestionType> types, int questions)
    {
        var list = Playable(types);
        return list.Select((t, i) => (t, n: questions / list.Count + (i < questions % list.Count ? 1 : 0)))
            .Where(x => x.n > 0).ToDictionary(x => x.t, x => x.n);
    }

    /// <summary>
    /// De types die samen kunnen: een type dat alleen een dag vult (<see cref="QuestionTypeInfo.Alone"/>) valt weg zodra er
    /// een ander type bij is: zo'n type speel je enkel als dag op zich (bv. De Zondag, of een special met enkel dat type).
    /// </summary>
    private static List<QuestionType> Playable(IEnumerable<QuestionType> types, bool fallback = true)
    {
        var list = types.Distinct().ToList();
        if (list.Any(t => !Get(t).Alone)) list = list.Where(t => !Get(t).Alone).ToList();
        else if (list.Count > 1) list = list.Take(1).ToList();
        return list.Count == 0 && fallback ? [QuestionType.WieBenIk] : list;
    }

    public const int DayMaxPoints = 1000;
    /// <summary>
    /// Wat een dag werkelijk wordt: de geplande types zonder de uitgeschakelde. Blijft er niets over
    /// (het type van die dag staat uit), dan wordt het een mix van alle types die nog aan staan, zonder de solo-types.
    /// Zit een solo-type samen met andere types in de planning (oude data), dan valt het weg, zoals in <see cref="Playable"/>.
    /// </summary>
    public static List<QuestionType> ResolveDay(IEnumerable<QuestionType> planned, ICollection<QuestionType> disabled)
    {
        var types = Playable(planned.Where(t => !disabled.Contains(t)).Distinct().Order(), fallback: false);
        if (types.Count == 0) types = All.Where(i => !disabled.Contains(i.Type) && !i.Alone).Select(i => i.Type).ToList();
        return types.Count == 0 ? [QuestionType.WieBenIk] : types;
    }

    /// <summary>
    /// De types van een dag volgens de weekplanning: de mix als er meer dan één type gekozen is, anders het ene type
    /// (geen planning = <see cref="DefaultFor"/>), en dan zoals <see cref="ResolveDay"/>.
    /// </summary>
    public static List<QuestionType> ResolveSchedule(
        QuestionType? type, IReadOnlyCollection<QuestionType>? mixTypes, DayOfWeek day, ICollection<QuestionType> disabled) =>
        day == ZondagDay ? ResolveDay([QuestionType.Krant], disabled)
            : ResolveDay(mixTypes is { Count: > 1 } ? mixTypes : [type ?? DefaultFor(day)], disabled);

    /// <summary>
    /// De vaste rubriek "De Zondag": de daily van elke zondag is altijd De Krant, wat de planning ook zegt. Staat het type
    /// uit, dan wordt het een mix van de andere types (zoals bij <see cref="ResolveDay"/>).
    /// </summary>
    public const DayOfWeek ZondagDay = DayOfWeek.Sunday;

    /// <summary>
    /// De types van een special, zonder de uitgeschakelde. Geen keuze = "Wie ben ik?"; staan ze allemaal uit, dan toch
    /// de gekozen types (een special wordt niet plots een mix van iets anders). Een solo-type samen met andere types valt
    /// weg (<see cref="Playable"/>). Een solo-type dat uit staat, wordt nooit "toch" gespeeld: een special met enkel
    /// De Krant of de kaart wordt dan "Wie ben ik?".
    /// </summary>
    public static List<QuestionType> ResolveSpecial(IReadOnlyCollection<QuestionType> types, ICollection<QuestionType> disabled)
    {
        IReadOnlyCollection<QuestionType> chosen = types.Count > 0 ? types : [QuestionType.WieBenIk];
        var enabled = Playable(chosen.Where(t => !disabled.Contains(t)).Distinct().Order(), fallback: false);
        if (enabled.Count > 0) return enabled;
        var regular = chosen.Where(t => !Get(t).Alone).Distinct().ToList();
        return regular.Count > 0 ? regular : [QuestionType.WieBenIk];
    }

    /// <summary>Het icoon van een mix (de iconen zijn namen van lijniconen in de client, zie Shared/Icon.razor).</summary>
    public const string MixIcon = "shuffle";

    /// <summary>De types van een dag: die van de mix, of het ene type.</summary>
    public static IReadOnlyCollection<QuestionType> DayTypes(DailyOverview day) => day.IsMix ? day.Types! : [day.Type];

    /// <summary>De naam van een dag ("Snelvuur" of "Mix"); de iconen tekent de client (TypesLabel).</summary>
    public static string DayName(DailyOverview day) => day.IsMix ? "Mix" : Get(day.Type).Name;

    /// <summary>Enkel de naam van een lijst types, zonder iconen: "Snelvuur" of "Mix"; leeg = "Wie ben ik?".</summary>
    public static string Name(IReadOnlyCollection<QuestionType>? types) => types switch
    {
        { Count: > 1 } => "Mix",
        { Count: 1 } => Get(types.First()).Name,
        _ => Get(QuestionType.WieBenIk).Name,
    };

    /// <summary>Standaard weekplanning (aanpasbaar in het admin-paneel).</summary>
    public static QuestionType DefaultFor(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => QuestionType.WieBenIk,
        DayOfWeek.Tuesday => QuestionType.Snelvuur,
        DayOfWeek.Wednesday => QuestionType.Carriere,
        DayOfWeek.Thursday => QuestionType.NietBij,
        DayOfWeek.Friday => QuestionType.Emoji,
        DayOfWeek.Saturday => QuestionType.Jaar,
        _ => QuestionType.Krant, // zondag: de vaste rubriek "De Zondag"
    };

    public static readonly DayOfWeek[] Week =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    public static string DayName(DayOfWeek d) => d switch
    {
        DayOfWeek.Monday => "Maandag",
        DayOfWeek.Tuesday => "Dinsdag",
        DayOfWeek.Wednesday => "Woensdag",
        DayOfWeek.Thursday => "Donderdag",
        DayOfWeek.Friday => "Vrijdag",
        DayOfWeek.Saturday => "Zaterdag",
        _ => "Zondag",
    };
}

/// <summary>Timing en puntentelling van de nieuwe vraagtypes. "Wie ben ik?" gebruikt <see cref="GameRules"/>.</summary>
public static class QuestionRules
{
    /// <summary>Langere gokken worden genegeerd: geen antwoord komt in de buurt, en zo blijft de database klein.</summary>
    public const int MaxGuessLength = 1000;

    /// <summary>Geen enkele vraag geeft minder tijd dan dit.</summary>
    public const double MinSeconds = 20;

    public const double SnelvuurSeconds = 20;
    public const double NietBijSeconds = 20;
    public const double JaarSeconds = 20;
    public const double EmojiSeconds = 20;
    public const double OpstellingSeconds = 100;
    /// <summary>Counter: 10 seconden per speler.</summary>
    public const double CounterSeconds = CounterPlayers * 10;
    public const double VolgordeSeconds = 60;

    /// <summary>Op volgorde: zoveel kaartjes per vraag.</summary>
    public const int VolgordeCards = 4;

    /// <summary>
    /// Op volgorde: zo lang vóór het einde stuurt de app een onafgewerkte volgorde zelf door. Binnen de speling van de
    /// server (<see cref="GameRules.LatencyGraceSeconds"/>), zodat ze ook bij een trage verbinding nog meetelt.
    /// </summary>
    public const double VolgordeAutoSendSeconds = GameRules.LatencyGraceSeconds - 0.1;

    /// <summary>
    /// Kaart: een kaartdag bestaat uit twee delen (twee vragen op dezelfde kaart). Deel 1 (<see cref="KaartClubsPart"/>):
    /// bij elke speld de club(s) kiezen. Deel 2 (<see cref="KaartStadiumsPart"/>): bij elke club(s) het stadion kiezen.
    /// </summary>
    public const int KaartParts = 2;
    public const int KaartClubsPart = 1, KaartStadiumsPart = 2;

    /// <summary>Kaart: zoveel punten per deel; de twee delen samen zijn de hele dag (<see cref="QuestionTypes.DayMaxPoints"/>).</summary>
    public const int KaartPartPoints = QuestionTypes.DayMaxPoints / KaartParts;

    /// <summary>Kaart: de tijd voor één deel (alle spelden samen, 20 seconden per speld). Daarna zijn de resterende spelden fout.</summary>
    public const double KaartSeconds = KaartPins * 20;

    /// <summary>Kaart: deze "gok" slaat de huidige speld over (telt als fout).</summary>
    public const string KaartSkip = "/overslaan";

    /// <summary>Kaart: scheidt de gekozen clubs bij een gedeeld stadion ("Club Brugge|Cercle Brugge").</summary>
    public const char KaartSeparator = '|';

    /// <summary>
    /// Kaart: elke gok begint met het nummer van de speld (1 = de eerste): "3:Club Brugge|Cercle Brugge" of "3:/overslaan".
    /// Een gok voor een andere speld dan de huidige (een dubbele tik, een oude request) doet niets.
    /// </summary>
    public const char KaartPinPrefix = ':';

    /// <summary>De gok voor speld <paramref name="pin"/> (1 = de eerste) met dit antwoord.</summary>
    public static string KaartGuess(int pin, string answer) => $"{pin}{KaartPinPrefix}{answer}";

    /// <summary>
    /// Types met deelpunten: de vraag is zelden helemaal juist, maar wat je vindt, telt. Alle solo-types
    /// (<see cref="QuestionTypeInfo.Alone"/>: De Zondag, Detectivedag, de kaart) plus opstelling, counter en De Makelaar.
    /// Hun punten tellen mee voor de XP ("Juiste antwoorden") ook als de vraag niet volledig juist is, en de dag- en
    /// special-overzichten tonen een deelscore als "deels" in plaats van fout, en het dagklassement telt ze apart als deels juist.
    /// </summary>
    public static bool PartialScores(QuestionType type) =>
        QuestionTypes.Get(type).Alone || type is QuestionType.Opstelling or QuestionType.Counter or QuestionType.Makelaar
            or QuestionType.Weegschaal;

    /// <summary>Niet helemaal juist, maar wel punten bij een type met deelpunten (<see cref="PartialScores"/>): deels juist, geen fout.</summary>
    public static bool IsPartial(bool correct, int points, QuestionType type) => !correct && points > 0 && PartialScores(type);

    /// <summary>
    /// Kaart: elke kaart heeft precies zoveel spelden, in elk land (10 clubs van een competitie, geen volledige reeks).
    /// Zo is een kaart in elk land even lang en is een speld in deel 2 altijd <see cref="KaartPointsPerPin"/> punten waard.
    /// Elke geldige gok zet één speld vast, dus ruim onder <see cref="GameRules.MaxGuessesPerQuestion"/>.
    /// </summary>
    public const int KaartPins = 10;

    /// <summary>
    /// Kaart: een speld is zoveel punten waard (500 / 10). In deel 1 verdeelt een gedeeld stadion zijn speld over de
    /// clubs, zodat het totaal per deel <see cref="KaartPartPoints"/> blijft (zie <see cref="KaartPoints"/>).
    /// </summary>
    public const int KaartPointsPerPin = KaartPartPoints / KaartPins;

    /// <summary>Kaart: een kaart zonder land (van vóór de landkaarten) is een kaart van België.</summary>
    public const string KaartDefaultCountry = "BE";

    /// <summary>
    /// Kaart, deel 2: hoe een stadion in de keuzelijst staat, met de capaciteit als hint ("Signal Iduna Park · 81.365").
    /// De stad staat er bewust niet bij: die zou bij de club meteen het antwoord geven.
    /// </summary>
    public static string KaartStadionLabel(string stadium, int? capacity) =>
        capacity is > 0 ? $"{stadium} · {capacity.Value.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("nl-BE"))}" : stadium;

    /// <summary>Counter: zoveel spelers per vraag, elk goed voor <see cref="CounterPointsPerPlayer"/> punten.</summary>
    public const int CounterPlayers = 25;
    public const int CounterPointsPerPlayer = 20;

    /// <summary>Counter: zoveel counters vullen een dag alleen (2 × 25 spelers × 20 punten = 1000).</summary>
    public const int CounterPerDay = QuestionTypes.DayMaxPoints / (CounterPlayers * CounterPointsPerPlayer);

    /// <summary>Counter: deze "gok" betekent doorspelen naar de volgende speler (niemand typt dit als naam).</summary>
    public const string CounterSkip = "/volgende";

    /// <summary>Wissel, rugnummer, mannetje en kluts onthullen in 5 stappen, net als de clubs van een carrièrepad.</summary>
    public const int RevealSteps = 5;

    /// <summary>Wissel, rugnummer, mannetje en kluts: elke zoveel seconden een stap erbij, daarna nog even tijd.</summary>
    public const double RevealStepSeconds = 7;
    public const double RevealExtraSeconds = 10;

    /// <summary>Carrièrepad en spelersfiche: elke zoveel seconden een club (of veld) erbij, daarna nog even tijd.</summary>
    public const double CarriereClubSeconds = 7;
    public const double CarriereExtraSeconds = 10;

    /// <summary>De Krant: één klok over het hele artikel.</summary>
    public const double KrantSeconds = 100;

    /// <summary>De Krant: elk artikel heeft precies zoveel gaten (4 artikels van 250 punten = 1000, dus ruim 83 per gat).</summary>
    public const int KrantGaps = 3;

    /// <summary>
    /// De Krant: zoveel pogingen voor het hele artikel. Een foute naam kost niets, dus je probeert er meer dan bij één
    /// vraag; het blijft een rem op scripts die namen afvuren.
    /// </summary>
    public const int KrantMaxGuesses = 100;

    /// <summary>Detectivedag: één klok per zaak (vier zaken per dag).</summary>
    public const double DetectiveSeconds = 210;

    /// <summary>Detectivedag: zoveel verklaringen staan open bij de start (met nul kan je enkel gokken).</summary>
    public const int DetectiveOpenAtStart = 2;

    /// <summary>Detectivedag: elke verklaring na de eerste <see cref="DetectiveOpenAtStart"/> kost zoveel punten, tot dit minimum.</summary>
    public const int DetectivePointsPerClue = 35;
    public const int DetectiveMinPoints = 75;

    /// <summary>Detectivedag: zoveel keer mag je iemand beschuldigen. Na een foute beschuldiging halveren de punten.</summary>
    public const int DetectiveAccusations = 2;

    /// <summary>Detectivedag: zoveel verdachten en verklaringen heeft een zaak.</summary>
    public const int DetectiveMinSuspects = 6;
    public const int DetectiveMaxSuspects = 8;
    public const int DetectiveMinClues = 4;
    public const int DetectiveMaxClues = 8;

    /// <summary>Detectivedag: deze "gok" roept de volgende getuige op; een getal is een beschuldiging (de verdachte).</summary>
    public const string DetectiveNextClue = "/getuige";

    /// <summary>Het Gat: één klok per vraag.</summary>
    public const double GatSeconds = 30;

    /// <summary>Het Gat: de hulplijn toont zoveel clubs (de juiste en de rest lokkers).</summary>
    public const int GatChoices = 4;

    /// <summary>Het Gat: deze "gok" vraagt de keuzes. Daarna is een foute keuze meteen het einde van de vraag.</summary>
    public const string GatAskChoices = "/keuzes";

    /// <summary>Het Gat: een pad heeft minstens zoveel clubs, anders is er geen gat dat niet aan de rand ligt.</summary>
    public const int GatMinClubs = 4;

    /// <summary>
    /// Het Gat: een club die minstens zo vaak in de carrièrepaden voorkomt, is "gekend" en krijgt voorrang als gat: zo
    /// wordt het geen AGOVV Apeldoorn als er ook een Napoli in het pad staat.
    /// </summary>
    public const int GatKnownClub = 3;

    /// <summary>
    /// Het Gat: hoe bekend de club van het gat is, in sterren. Hoe meer carrièrepaden de club hebben, hoe bekender:
    /// minstens 30 paden = 1 ster (Anderlecht, Manchester United), 15 = 2, 8 = 3, 4 = 4, minder = 5 (SC Freiburg).
    /// </summary>
    public static readonly int[] GatClubStarPaths = [30, 15, 8, 4];

    public static int GatClubStars(int paths)
    {
        for (var i = 0; i < GatClubStarPaths.Length; i++)
            if (paths >= GatClubStarPaths[i]) return i + 1;
        return Difficulty.Max;
    }

    /// <summary>Het Gat: de moeilijkheid van de vraag is het gemiddelde van de speler en de club, naar boven afgerond.</summary>
    public static int GatDifficulty(int playerStars, int clubStars) =>
        Difficulty.Clamp((int)Math.Round((Difficulty.Clamp(playerStars) + Difficulty.Clamp(clubStars)) / 2.0, MidpointRounding.AwayFromZero));

    /// <summary>Het Gat: 100 bij een bliksemsnel antwoord, 50 op de valreep, min strafpunten; de helft met de keuzes.</summary>
    public static int GatPoints(double elapsed, int wrongGuesses, bool choices)
    {
        var points = Math.Max(0, SpeedPoints(elapsed, GatSeconds) - wrongGuesses * GameRules.WrongGuessPenalty);
        return choices ? points / 2 : points;
    }

    /// <summary>Eindstand: één klok per vraag, zoals bij Het Gat. De hulplijn is dezelfde (<see cref="GatAskChoices"/>, <see cref="GatChoices"/>).</summary>
    public const double EindstandSeconds = 30;

    /// <summary>Eindstand: de soorten tabellen. Bij een kwalificatiegroep mag het gat enkel in de top <see cref="EindstandQualifierTop"/>.</summary>
    public const string EindstandCompetitie = "competitie", EindstandEindronde = "eindronde", EindstandKwalificatie = "kwalificatie";

    public const int EindstandQualifierTop = 3;

    /// <summary>Eindstand: deze ploeg is nooit het gat (in een groep van België zou dat te makkelijk zijn).</summary>
    public const string EindstandNeverGap = "België";

    /// <summary>
    /// Eindstand: hoogstens zoveel buitenlandse tabellen per reeks (daily of special): een buitenlandse stand is voor een
    /// Vlaamse fan pittig. Een special met het thema van de tabel (bv. "premier-league") telt die tabellen niet mee.
    /// Zijn er te weinig andere tabellen, dan toch meer: een volle reeks gaat voor.
    /// </summary>
    public const int EindstandMaxBuitenland = 2;

    /// <summary>
    /// De Zondag: zoveel sterren speling rond het moeilijkheidsplan (1-3-3-5). Zo komt de opwarmer uit 1-2 sterren, het
    /// midden uit 2-4 en de uitsmijter uit 4-5, en beslist daarbinnen de rotatie (langst niet gebruikt). Zonder speling
    /// kwamen elke zondag dezelfde twee artikels van 1 en van 5 sterren terug, en die van 2 en 4 sterren nooit.
    /// </summary>
    public const int KrantDifficultyMargin = 1;

    /// <summary>Eindstand: een tabel met een van deze tags is Belgisch (onze competitie of een groep van de Rode Duivels).</summary>
    public static readonly string[] EindstandBelgischeTags = ["belgie", "rode-duivels"];

    /// <summary>Eindstand: is deze tabel buitenlands (geen tag uit <see cref="EindstandBelgischeTags"/>)?</summary>
    public static bool EindstandBuitenland(IEnumerable<string> tags) => !tags.Any(EindstandBelgischeTags.Contains);

    /// <summary>Eindstand: een competitie toont de top 6 (of de 4 play-offploegen), een groep alle ploegen (4 op een eindronde, 5–6 in de kwalificatie).</summary>
    public const int EindstandMinRows = 4, EindstandMaxRows = 6;

    /// <summary>
    /// Eindstand: de moeilijkheid van de vraag is die van de tabel, een ster makkelijker als de kampioen ontbreekt en een
    /// ster moeilijker vanaf de vijfde plaats.
    /// </summary>
    public static int EindstandDifficulty(int tableStars, int place) =>
        Difficulty.Clamp(Difficulty.Clamp(tableStars) + (place == 1 ? -1 : place >= 5 ? 1 : 0));

    /// <summary>Eindstand: dezelfde punten als Het Gat: 100 → 50 met de klok, min strafpunten, de helft met de keuzes.</summary>
    public static int EindstandPoints(double elapsed, int wrongGuesses, bool choices)
    {
        var points = Math.Max(0, SpeedPoints(elapsed, EindstandSeconds) - wrongGuesses * GameRules.WrongGuessPenalty);
        return choices ? points / 2 : points;
    }

    /// <summary>De Weegschaal: zoveel weegschalen in één vraag. Eén keuze uit twee is een gok; drie maken er een vraag van.</summary>
    public const int WeegschaalScales = 3;

    /// <summary>
    /// De Weegschaal: elke weegschaal heeft zijn eigen snelheidsklok (100 → 50 % van zijn punten). Na een tik kantelt de
    /// weegschaal en staan de getallen even op het scherm: die pauze telt niet mee voor de volgende weegschaal.
    /// </summary>
    public const double WeegschaalScaleSeconds = 12, WeegschaalRevealSeconds = 2.5;

    /// <summary>De Weegschaal: één klok voor de hele vraag: elke weegschaal zijn tijd, plus de pauzes ertussen.</summary>
    public const double WeegschaalSeconds = WeegschaalScales * WeegschaalScaleSeconds + (WeegschaalScales - 1) * WeegschaalRevealSeconds;

    /// <summary>De Weegschaal: de twee kanten (de gok is "weegschaal:kant", zie <see cref="WeegschaalGuess"/>).</summary>
    public const int WeegschaalLeft = 0, WeegschaalRight = 1;

    /// <summary>
    /// De Weegschaal: de totalen van de twee kanten liggen hoogstens zoveel uit elkaar (als deel van de zwaarste kant), en
    /// zijn nooit gelijk. Zo is het spannend zonder een loterij te worden.
    /// </summary>
    public const double WeegschaalMaxGap = 0.15;

    /// <summary>
    /// De Weegschaal: de zwaarste kant weegt minstens zoveel meer (in de eenheid van de maatstaf: interlands, goals, mln €).
    /// Een verschil van 1 of 2 is geen kennis meer maar een gok.
    /// </summary>
    public const double WeegschaalMinDifference = 25;

    /// <summary>
    /// De Weegschaal: het grootste toegelaten verschil bij deze zwaarste kant: <see cref="WeegschaalMaxGap"/> ervan, maar
    /// nooit minder dan twee keer <see cref="WeegschaalMinDifference"/> (anders past er bij kleine totalen, zoals één
    /// topper tegen drie spelers, niets meer tussen).
    /// </summary>
    public static double WeegschaalMaxDifference(double heavier) => Math.Max(WeegschaalMaxGap * heavier, 2 * WeegschaalMinDifference);

    /// <summary>De Weegschaal: ligt het verschil tussen deze totalen binnen de regels (ruim genoeg, niet te groot)?</summary>
    public static bool WeegschaalFair(double left, double right) =>
        Math.Abs(left - right) is var diff && diff >= WeegschaalMinDifference && diff <= WeegschaalMaxDifference(Math.Max(left, right));

    /// <summary>De Weegschaal: een maatstaf heeft minstens zoveel spelers (anders komen dezelfde namen steeds terug).</summary>
    public const int WeegschaalMinPlayers = 12;

    /// <summary>
    /// De Weegschaal: een maatstaf mag hoogstens zoveel vragen van één reeks dragen (elk met andere weegschalen, liefst
    /// met andere spelers). Liever verschillende maatstaven: die komen eerst.
    /// </summary>
    public const int WeegschaalPerMaatstaf = 2;

    /// <summary>
    /// De Weegschaal: hoeveel spelers per kant (de kleine kant eerst). Meestal 3 tegen 3; soms één topper of een duo tegen
    /// een groepje: dat geeft de verrassing ("hij alleen weegt zwaarder?"). Een vorm die twee keer staat, komt vaker.
    /// </summary>
    public static readonly (int Small, int Big)[] WeegschaalShapes = [(3, 3), (3, 3), (1, 3), (2, 4)];

    /// <summary>De Weegschaal: de gok voor weegschaal <paramref name="scale"/> (1 = de eerste) en kant <paramref name="side"/>.</summary>
    public static string WeegschaalGuess(int scale, int side) => $"{scale}{KaartPinPrefix}{side}";

    /// <summary>De Weegschaal: wat een weegschaal hoogstens waard is (34 + 33 + 33 = 100). <paramref name="scale"/> begint bij 0.</summary>
    public static int WeegschaalScaleMax(int scale)
    {
        var max = QuestionTypes.Get(QuestionType.Weegschaal).MaxPoints;
        return max / WeegschaalScales + (scale < max % WeegschaalScales ? 1 : 0);
    }

    /// <summary>De Weegschaal: de punten voor een juiste weegschaal, na <paramref name="seconds"/> op die weegschaal.</summary>
    public static int WeegschaalPoints(int scale, double seconds) =>
        (int)Math.Round(WeegschaalScaleMax(scale) * SpeedPoints(seconds, WeegschaalScaleSeconds) / 100.0, MidpointRounding.AwayFromZero);

    /// <summary>Koppelen: zoveel paren per vraag (5 past op een gsm van 375 px zonder te scrollen).</summary>
    public const int KoppelenPairs = 5;

    /// <summary>
    /// Koppelen is een dag op zich (<see cref="QuestionTypeInfo.Alone"/>): zoveel rondes, samen de hele dag
    /// (<see cref="QuestionTypes.DayMaxPoints"/>), dus elke ronde 250 punten.
    /// </summary>
    public const int KoppelenRounds = 4;

    /// <summary>Koppelen: een juiste koppeling is zoveel punten waard (× de snelheidsfactor, zie <see cref="KoppelenPoints"/>): 5 × 50 = 250.</summary>
    public const int KoppelenPointsPerPair = QuestionTypes.DayMaxPoints / KoppelenRounds / KoppelenPairs;

    /// <summary>Koppelen: één klok per ronde.</summary>
    public const double KoppelenSeconds = 45;

    /// <summary>
    /// Koppelen: een thema mag zoveel rondes van één dag dragen, telkens met andere paren (zoals een maatstaf bij De
    /// Weegschaal). Liever verschillende thema's: die komen eerst.
    /// </summary>
    public const int KoppelenPerThema = 2;

    /// <summary>Koppelen: een thema heeft minstens zoveel paren, anders komen dezelfde paren steeds terug.</summary>
    public const int KoppelenMinPool = 10;

    /// <summary>
    /// Koppelen: een kaartje rechts verraadt zijn partner als het een woord van minstens zoveel letters van het kaartje
    /// links (of zijn regeltje) bevat, bv. "Charleroi" in "Stade du Pays de Charleroi". Kortere woorden ("FC", "de") tellen niet.
    /// </summary>
    public const int KoppelenLeakWordLength = 4;

    /// <summary>
    /// Koppelen: zo lang vóór het einde stuurt de app de koppelingen die er liggen zelf door (zoals bij Op volgorde).
    /// Losse kaartjes tellen dan als fout.
    /// </summary>
    public const double KoppelenAutoSendSeconds = VolgordeAutoSendSeconds;

    /// <summary>Koppelen: in de gok staat dit voor een kaartje links dat nergens aan gekoppeld is.</summary>
    public const int KoppelenNone = -1;

    /// <summary>
    /// Koppelen: de punten voor <paramref name="right"/> juiste koppelingen, ingestuurd na <paramref name="elapsed"/>
    /// seconden: 50 per juist paar × de snelheidsfactor (100 % → 50 % over de hele klok), zoals De Weegschaal.
    /// Met 5 paren zijn 0, 1, 2, 3 of 5 juist mogelijk (4 juist kan niet: dan ligt de vijfde ook juist).
    /// </summary>
    public static int KoppelenPoints(int right, double elapsed) =>
        (int)Math.Round(Math.Clamp(right, 0, KoppelenPairs) * KoppelenPointsPerPair * SpeedPoints(elapsed, KoppelenSeconds) / 100.0,
            MidpointRounding.AwayFromZero);

    /// <summary>Koppelen: de gok, per kaartje links de index van het kaartje rechts (of <see cref="KoppelenNone"/>): "2,0,-1,4,1".</summary>
    public static string KoppelenGuess(IEnumerable<int> rightPerLeft) => string.Join(",", rightPerLeft);

    /// <summary>De Makelaar: één klok voor de hele ronde, van 23:58:30 tot middernacht.</summary>
    public const double MakelaarSeconds = 90;

    /// <summary>De Makelaar: zoveel spelers in de portefeuille en zoveel telefoontjes; de rest zijn lokkers.</summary>
    public const int MakelaarPortfolio = 8, MakelaarCalls = 5;

    /// <summary>De Makelaar: een dag met enkel dit type heeft zoveel rondes (meer wordt te lang).</summary>
    public const int MakelaarPerDay = 3;

    /// <summary>
    /// De Makelaar: zoveel punten per juiste deal, en hoogstens zoveel commissie: het deel van de klok dat nog over is
    /// wanneer de laatste deal rond is, naar rato van de juiste deals. Wie niet alle telefoontjes afhandelt, krijgt geen commissie.
    /// Een ronde is zo 333 punten waard: drie rondes vullen een dag (999).
    /// </summary>
    public const int MakelaarDealPoints = 60, MakelaarCommission = 33;

    /// <summary>De Makelaar: de scout bellen (één lokker valt weg) kan één keer per ronde en kost zoveel punten.</summary>
    public const int MakelaarScoutCost = 40;

    /// <summary>De Makelaar: deze "gok" belt de scout; een deal is "telefoontje:kaart" (zie <see cref="MakelaarGuess"/>).</summary>
    public const string MakelaarScout = "/scout";

    /// <summary>
    /// De Makelaar: de deal voor telefoontje <paramref name="call"/> (1 = het eerste) met de getoonde kaart <paramref name="card"/>
    /// (0 = de eerste). Een deal voor een ander telefoontje dan het huidige (een dubbele tik) doet niets.
    /// </summary>
    public static string MakelaarGuess(int call, int card) => $"{call}{KaartPinPrefix}{card}";

    /// <summary>De Makelaar: de punten. Commissie enkel als alle telefoontjes afgehandeld zijn; de scout kost punten, nooit onder 0.</summary>
    public static int MakelaarPoints(int right, bool allCalls, double secondsLeft, bool scout)
    {
        var commission = allCalls
            ? (int)Math.Round(MakelaarCommission * (double)right / MakelaarCalls * Math.Clamp(secondsLeft / MakelaarSeconds, 0, 1))
            : 0;
        return Math.Max(0, right * MakelaarDealPoints + commission - (scout ? MakelaarScoutCost : 0));
    }

    /// <summary>
    /// De Makelaar: de velden waarmee een eis controleerbaar wordt tegen de spelersfiche (<see cref="FicheData"/>).
    /// positie: een van de posities ("Spits|Linksbuiten"), land: de nationaliteit, de rest een grens (inclusief).
    /// </summary>
    public static readonly string[] MakelaarVelden =
        ["positie", "land", "minLengte", "maxLengte", "geborenVanaf", "geborenTot", "minInterlands", "maxInterlands"];

    /// <summary>
    /// De Makelaar: voldoet deze speler aan de eis? Null als de eis niet gestructureerd is (vrije tekst, bv. een carrière-eis)
    /// of de waarde ongeldig is.
    /// </summary>
    public static bool? MakelaarFits(MakelaarEis eis, FicheData f)
    {
        if (string.IsNullOrWhiteSpace(eis.Veld) || string.IsNullOrWhiteSpace(eis.Waarde)) return null;
        var waarde = eis.Waarde.Trim();
        if (eis.Veld == "positie")
            return waarde.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Any(p => string.Equals(p, f.Position, StringComparison.OrdinalIgnoreCase));
        if (eis.Veld == "land") return string.Equals(waarde, f.Country, StringComparison.OrdinalIgnoreCase);
        if (!int.TryParse(waarde, out var n)) return null;
        return eis.Veld switch
        {
            "minLengte" => f.Height >= n,
            "maxLengte" => f.Height <= n,
            "geborenVanaf" => f.BirthYear >= n,
            "geborenTot" => f.BirthYear <= n,
            "minInterlands" => f.Caps >= n,
            "maxInterlands" => f.Caps <= n,
            _ => null,
        };
    }

    /// <summary>Lijst: één klok voor de hele lijst (zie <see cref="LijstSecondsFor"/>).</summary>
    public const double LijstSeconds = 240;

    /// <summary>Lijst: een korte lijst (tot <see cref="LijstShortNames"/> namen, bv. een top 10) krijgt een kortere klok.</summary>
    public const double LijstShortSeconds = 120;
    public const int LijstShortNames = 12;

    /// <summary>Lijst: de klok voor een lijst met <paramref name="names"/> namen.</summary>
    public static double LijstSecondsFor(int names) => names <= LijstShortNames ? LijstShortSeconds : LijstSeconds;

    /// <summary>
    /// Welke vragen de admin op een datum kan vastzetten als daily (zie /admin/planning): een type dat in zijn eentje een
    /// hele dag vult met één vraag. Voorlopig enkel een lijst. Zondag blijft De Zondag (<see cref="QuestionTypes.ZondagDay"/>).
    /// </summary>
    public static bool CanPin(QuestionType type) => type == QuestionType.Lijst;

    public static bool CanPinOn(DateOnly date) => date.DayOfWeek != QuestionTypes.ZondagDay;

    /// <summary>
    /// Lijst: zoveel pogingen voor de hele lijst. Een foute naam kost niets, dus je probeert er veel; het blijft een rem op
    /// scripts die namen afvuren.
    /// </summary>
    public const int LijstMaxGuesses = 150;

    /// <summary>Lijst: het maximum naar rato van de gevonden namen (een naam die meerdere rijen vult, telt één keer).</summary>
    public static int LijstPoints(int found, int names) =>
        names == 0 ? 0 : (int)Math.Round((double)QuestionTypes.Get(QuestionType.Lijst).MaxPoints * found / names);

    /// <summary>
    /// Peildatum (<c>asOf</c> op een vraag of speler): tijdgevoelige inhoud (een record, "stand na seizoen …", een actieve
    /// speler, de huidige club) klopte op die datum. Is ze ouder dan dit, dan is de inhoud verouderd: ze speelt niet meer
    /// (daily, specials, online) en het admin-paneel toont ze als verouderd, tot de agent inhoud-onderhoud ze bijwerkt.
    /// Ruim één interland- en transferperiode, zodat inhoud die na elke periode nagekeken wordt nooit uitvalt.
    /// Geen peildatum = tijdloos (een afgelopen gebeurtenis, een gestopte speler): veroudert nooit.
    /// </summary>
    public const int MaxAgeDays = 120;

    /// <summary>Is inhoud met deze peildatum verouderd op <paramref name="today"/>? Zonder peildatum nooit.</summary>
    public static bool IsStale(DateOnly? asOf, DateOnly today) => asOf is { } d && d < FreshFrom(today);

    /// <summary>De oudste peildatum die op <paramref name="today"/> nog geldt (voor een query: AsOf == null || AsOf >= dit).</summary>
    public static DateOnly FreshFrom(DateOnly today) => today.AddDays(-MaxAgeDays);

    /// <summary>Opstelling: zoveel namen van de elf moet je aanvullen.</summary>
    public const int OpstellingBlanks = 6;

    public const int MinYear = 1970;
    public const int MaxYear = 2026;

    /// <summary>Spelers van vóór 2005 hebben dit tijdperk (<c>Player.Era</c>); de andere zijn "modern".</summary>
    public const string ClassicEra = "classic";

    /// <summary>Een daily (of special) heeft maximaal zoveel klassiekers bij de spelersvragen.</summary>
    public const int MaxClassicPerDay = 2;

    /// <summary>Thema van vragen en spelers over vrouwenvoetbal.</summary>
    public const string VrouwenTag = "vrouwen";

    /// <summary>
    /// Een daily (of een special met een ander thema) heeft hoogstens zoveel vragen over vrouwenvoetbal: de meeste spelers
    /// kennen het nog weinig, zo leren ze het kennen zonder dat een hele reeks onhaalbaar wordt.
    /// </summary>
    public const int MaxVrouwenPerDay = 1;

    public static bool IsVrouwen(IEnumerable<string> tags) => tags.Contains(VrouwenTag);

    /// <summary>
    /// Types waarbij het antwoord het onderwerp is (een speler of club): die komt nooit twee keer voor in één reeks
    /// (bv. een feit- én een rebus-raadsel over dezelfde speler). Bij de andere types mag een antwoord terugkomen.
    /// </summary>
    public static bool AnswerIsSubject(QuestionType type) =>
        type is QuestionType.Emoji or QuestionType.Carriere or QuestionType.Wissel or QuestionType.Rugnummer or QuestionType.Mannetje
            or QuestionType.Fiche or QuestionType.CloseUp or QuestionType.Gat or QuestionType.Groepschat;

    /// <summary>Juist antwoord: 100 bij een bliksemsnel antwoord, 50 op de valreep.</summary>
    public static int SpeedPoints(double elapsed, double limit) =>
        (int)Math.Round(50 + 50 * Math.Clamp(1 - Math.Max(0, elapsed - GameRules.LatencyGraceSeconds) / limit, 0, 1));

    /// <summary>
    /// Types die stap voor stap onthullen (carrièrepad, wissel, rugnummer, mannetje, kluts, close-up):
    /// elke <see cref="StepSeconds"/> seconden een stap erbij, daarna nog even tijd (<see cref="ExtraSeconds"/>).
    /// </summary>
    public static bool Reveals(QuestionType type) =>
        type is QuestionType.Carriere or QuestionType.Wissel or QuestionType.Rugnummer or QuestionType.Mannetje or QuestionType.Kluts
            or QuestionType.CloseUp or QuestionType.Groepschat;

    /// <summary>De Groepschat: elke chat heeft precies zoveel berichten (zo is het puntenverloop voor elke chat gelijk).</summary>
    public const int GroepschatMessages = 6;

    /// <summary>De Groepschat: om de zoveel seconden een bericht erbij (8 voelde te traag, beslist op 05/11).</summary>
    public const double GroepschatStepSeconds = 6;

    /// <summary>De Groepschat: een bericht is hoogstens zoveel tekens lang (past in een bubbel op een gsm).</summary>
    public const int GroepschatMaxText = 120;

    /// <summary>De Groepschat: een echte, bekende bijnaam verraadt veel en mag pas vanaf dit bericht (1 = het eerste).</summary>
    public const int GroepschatEchtFrom = 5;

    /// <summary>De Groepschat: de soorten bijnamen (bij een rol zoals "Trainer" staat er geen).</summary>
    public const string GroepschatEcht = "echt", GroepschatVerzonnen = "verzonnen";

    /// <summary>De Groepschat: de vaste melding bovenaan elke chat.</summary>
    public const string GroepschatNotice = "Gespeelde chat. De hints kloppen, de berichten zijn verzonnen.";

    /// <summary>De Groepschat: hoogstens zoveel soorten emoji onder één bericht, elk door hoogstens zoveel leden.</summary>
    public const int GroepschatMaxReactionKinds = 3, GroepschatMaxReactionCount = 25;

    /// <summary>De Groepschat: een citaat bij een antwoord toont hoogstens zoveel tekens van het oorspronkelijke bericht.</summary>
    public const int GroepschatQuoteLength = 48;

    /// <summary>De Groepschat: zoveel seconden voor het volgende bericht toont de chat "... typt".</summary>
    public const double GroepschatTypingSeconds = 2;

    /// <summary>
    /// Close-up: hoe wazig elke stap is, als sigma van de vervaging in verhouding tot de lange kant van de foto (0 = scherp).
    /// Stap 1 toont enkel kleuren en vormen, de laatste stap de scherpe foto. In verhouding, zodat een stap even wazig is
    /// bij een staande en een liggende foto en bij elke grootte.
    /// </summary>
    public static readonly IReadOnlyList<double> CloseUpBlurs = [0.035, 0.022, 0.013, 0.006, 0];

    /// <summary>Close-up: de sigma van de vervaging bij stap <paramref name="step"/> voor een foto met deze lange kant (in pixels).</summary>
    public static double CloseUpBlur(int step, int longSide) =>
        CloseUpBlurs[Math.Clamp(step, 1, CloseUpBlurs.Count) - 1] * longSide;

    /// <summary>Close-up: de soorten foto's, met de vraag die erbij hoort.</summary>
    public const string CloseUpSpeler = "speler", CloseUpStadion = "stadion";

    /// <summary>Close-up: een foto is minstens zo breed of hoog (in pixels, aan de lange kant).</summary>
    public const int CloseUpMinSize = 1000;

    /// <summary>
    /// Close-up: mag deze licentie? CC0, publiek domein, CC BY en CC BY-SA wel; niet-commercieel (NC) en geen bewerkingen
    /// (ND) niet, want vervagen en verkleinen zijn bewerkingen.
    /// </summary>
    public static bool CloseUpLicenseOk(string? license)
    {
        var l = (license ?? "").Trim().ToUpperInvariant();
        var parts = l.Split([' ', '-', '/'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Contains("NC") || parts.Contains("ND")) return false;
        return l.StartsWith("CC0") || l.StartsWith("PUBLIC DOMAIN") || l.StartsWith("PD") || l.StartsWith("CC BY");
    }

    /// <summary>Close-up: elke zoveel seconden wordt de foto een stap scherper (sneller dan de andere onthullende types).</summary>
    public const double CloseUpStepSeconds = 5;

    /// <summary>
    /// Close-up: zoveel punten minder per stap. De stappen gaan sneller dan bij de andere onthullende types, dus de punten
    /// zakken trager: 100 bij de wazigste foto, 80 bij de scherpe.
    /// </summary>
    public const int CloseUpPointsPerStep = 5;

    /// <summary>Close-up: de punten bij deze stap, min strafpunten voor foute namen.</summary>
    public static int CloseUpPoints(int step, int wrongGuesses) =>
        Math.Max(0, 100 - (Math.Clamp(step, 1, RevealSteps) - 1) * CloseUpPointsPerStep - wrongGuesses * GameRules.WrongGuessPenalty);

    public static int CloseUpPointsAt(double elapsed, int wrongGuesses) =>
        CloseUpPoints(RevealStep(Math.Max(0, elapsed - GameRules.LatencyGraceSeconds), RevealSteps, CloseUpStepSeconds), wrongGuesses);

    /// <summary>Om de hoeveel seconden een onthullend type (ook de spelersfiche) een stap bijgeeft.</summary>
    public static double StepSeconds(QuestionType type) => type switch
    {
        QuestionType.Carriere or QuestionType.Fiche => CarriereClubSeconds,
        QuestionType.CloseUp => CloseUpStepSeconds,
        QuestionType.Groepschat => GroepschatStepSeconds,
        _ => RevealStepSeconds,
    };

    /// <summary>Hoe lang je na de laatste stap van een onthullend type nog kan antwoorden.</summary>
    public static double ExtraSeconds(QuestionType type) =>
        type is QuestionType.Carriere or QuestionType.Fiche ? CarriereExtraSeconds : RevealExtraSeconds;

    public static int RevealStep(double elapsed, int steps, double stepSeconds = RevealStepSeconds) =>
        Math.Clamp(1 + (int)Math.Floor(Math.Max(0, elapsed) / stepSeconds), 1, steps);

    public static double RevealLimit(int steps, double stepSeconds = RevealStepSeconds, double extraSeconds = RevealExtraSeconds) =>
        Math.Max(MinSeconds, steps * stepSeconds + extraSeconds);

    /// <summary>100 bij de eerste stap, 10 minder per extra stap, minimum 50; min strafpunten.</summary>
    public static int RevealPoints(int step, int wrongGuesses) =>
        Math.Max(0, Math.Max(50, 100 - (step - 1) * 10) - wrongGuesses * GameRules.WrongGuessPenalty);

    public static int RevealPointsAt(double elapsed, int steps, int wrongGuesses, double stepSeconds = RevealStepSeconds) =>
        RevealPoints(RevealStep(Math.Max(0, elapsed - GameRules.LatencyGraceSeconds), steps, stepSeconds), wrongGuesses);

    public static int CarriereVisible(double elapsed, int clubs) => RevealStep(elapsed, clubs, CarriereClubSeconds);

    public static double CarriereLimit(int clubs) => RevealLimit(clubs, CarriereClubSeconds, CarriereExtraSeconds);

    /// <summary>100 bij de eerste club, 10 minder per extra club, minimum 50; min strafpunten.</summary>
    public static int CarrierePoints(double elapsed, int clubs, int wrongGuesses) =>
        RevealPointsAt(elapsed, clubs, wrongGuesses, CarriereClubSeconds);

    /// <summary>Spelersfiche: zoveel velden heeft een fiche (lengte, geboortejaar, positie, interlands, land, club).</summary>
    public const int FicheFields = 6;

    /// <summary>Spelersfiche: zoveel velden staan meteen samen open (lengte, geboortejaar, positie), goed voor 100 punten.</summary>
    public const int FicheOpenAtStart = 3;

    /// <summary>
    /// Spelersfiche: zoveel stappen; de eerste opent <see cref="FicheOpenAtStart"/> velden, elke volgende één.
    /// De klok rekent <see cref="CarriereClubSeconds"/> seconden per veld (de eerste stap duurt dus drie keer zo lang),
    /// en elke foute naam opent ook een stap.
    /// </summary>
    public const int FicheSteps = FicheFields - FicheOpenAtStart + 1;

    /// <summary>Spelersfiche: zoveel velden staan open bij deze stap.</summary>
    public static int FicheOpenFields(int step) => step + FicheOpenAtStart - 1;

    /// <summary>
    /// Spelersfiche: de stap waar de vraag nu staat (1..<see cref="FicheSteps"/>): de stappen die de klok opende, plus één
    /// per foute naam.
    /// </summary>
    public static int FicheStep(double elapsed, int wrongGuesses) =>
        Math.Clamp(FicheClockStep(elapsed) + wrongGuesses, 1, FicheSteps);

    /// <summary>Spelersfiche: de stap die de klok alleen al opende (zonder foute namen).</summary>
    public static int FicheClockStep(double elapsed) =>
        Math.Max(1, RevealStep(elapsed, FicheFields, CarriereClubSeconds) - (FicheOpenAtStart - 1));

    public static double FicheLimit => RevealLimit(FicheFields, CarriereClubSeconds, CarriereExtraSeconds);

    /// <summary>Spelersfiche: een foute naam terwijl alle velden al open stonden, beëindigt de vraag (0 punten).</summary>
    public static bool FicheEndsOnWrong(double elapsed, int wrongGuesses) => FicheStep(elapsed, wrongGuesses) >= FicheSteps;

    /// <summary>Spelersfiche: de stap die de interlands (veld 4) opent; pas dan mag de peildatum zichtbaar zijn.</summary>
    public const int FicheCapsStep = 4 - FicheOpenAtStart + 1;

    /// <summary>Spelersfiche: de grenzen die het admin-paneel en de server controleren.</summary>
    public const int FicheMinHeight = 150, FicheMaxHeight = 215, FicheMinBirthYear = 1900, FicheMaxBirthYear = MaxYear - 15;

    /// <summary>
    /// Spelersfiche: 100 met de eerste drie velden, 10 minder per veld erna, dus minstens 70 als je het weet. Een foute naam kost geen
    /// strafpunten: die opent al het volgende veld.
    /// </summary>
    public static int FichePoints(double elapsed, int wrongGuesses) =>
        RevealPoints(FicheStep(Math.Max(0, elapsed - GameRules.LatencyGraceSeconds), wrongGuesses), 0);

    public static int CounterPoints(int found) => found * CounterPointsPerPlayer;

    /// <summary>Zoveel pogingen mag je op één vraag doen; daarna stopt ze (zie <see cref="GameRules.MaxGuessesPerQuestion"/>).</summary>
    public static int MaxGuesses(QuestionType type) => type switch
    {
        QuestionType.Krant => KrantMaxGuesses,
        QuestionType.Counter => CounterMaxGuesses,
        QuestionType.Lijst => LijstMaxGuesses,
        _ => GameRules.MaxGuessesPerQuestion,
    };

    /// <summary>Counter: elke speler kost minstens één poging (raden of doorspelen), dus ruimer dan de gewone limiet.</summary>
    public const int CounterMaxGuesses = CounterPlayers * 4;

    /// <summary>
    /// De Krant, een getal: welk deel van de punten van het gat. Exact 1, één stap ernaast 0,4, twee 0,2, verder niets:
    /// er zijn maar drie gaten, dus bijna juist is veel minder waard dan juist. Een stap is <paramref name="tolerance"/> (bv. 1 minuut, of 5 bij een bedrag in miljoen).
    /// </summary>
    public static double KrantNumberScore(int guess, int answer, int tolerance)
    {
        var steps = (int)Math.Ceiling(Math.Abs((long)guess - answer) / (double)Math.Max(1, tolerance));
        return steps switch { 0 => 1, 1 => 0.4, 2 => 0.2, _ => 0 };
    }

    /// <summary>De Krant: het maximum verdeeld over de gaten; <paramref name="score"/> is de som van de delen per gat.</summary>
    public static int KrantPoints(double score, int gaps) =>
        gaps == 0 ? 0 : (int)Math.Round(QuestionTypes.Get(QuestionType.Krant).MaxPoints * score / gaps);

    /// <summary>
    /// Detectivedag: wat de dader aanwijzen nu oplevert. 250 met enkel de verklaringen van bij de start, 35 minder per
    /// extra verklaring (minimum 75), de helft na een foute beschuldiging.
    /// </summary>
    public static int DetectivePoints(int opened, int wrongAccusations)
    {
        if (wrongAccusations >= DetectiveAccusations) return 0;
        var points = Math.Max(DetectiveMinPoints,
            QuestionTypes.Get(QuestionType.Detective).MaxPoints - Math.Max(0, opened - DetectiveOpenAtStart) * DetectivePointsPerClue);
        return wrongAccusations == 0 ? points : points / 2;
    }

    public static int EmojiPoints(double elapsed, int wrongGuesses) =>
        Math.Max(0, SpeedPoints(elapsed, EmojiSeconds) - wrongGuesses * GameRules.WrongGuessPenalty);

    /// <summary>Exact juist 100, één jaar ernaast 75, twee 50, drie 25.</summary>
    public static int JaarPoints(int guess, int year) => Math.Abs(guess - year) switch
    {
        0 => 100,
        1 => 75,
        2 => 50,
        3 => 25,
        _ => 0,
    };

    /// <summary>Opstelling: het maximum (alle namen gevonden) naar rato van de gevonden namen.</summary>
    public static int OpstellingPoints(int found, int blanks) =>
        blanks == 0 ? 0 : (int)Math.Round((double)QuestionTypes.Get(QuestionType.Opstelling).MaxPoints * found / blanks);

    /// <summary>
    /// Op volgorde: het maximum naar rato van de paren die in de juiste volgorde staan. <paramref name="order"/> is de
    /// gekozen volgorde als indexen in de juiste volgorde (0 hoort eerst). Twee buren omwisselen kost zo maar één paar.
    /// </summary>
    public static int VolgordePoints(IReadOnlyList<int> order)
    {
        var pairs = order.Count * (order.Count - 1) / 2;
        if (pairs == 0) return 0;
        var right = 0;
        for (var i = 0; i < order.Count; i++)
            for (var j = i + 1; j < order.Count; j++)
                if (order[i] < order[j]) right++;
        return (int)Math.Round((double)QuestionTypes.Get(QuestionType.Volgorde).MaxPoints * right / pairs);
    }

    /// <summary>
    /// Kaart: de punten van één deel (<see cref="KaartPartPoints"/>) naar rato, naar beneden afgerond. Deel 1: juiste clubs
    /// van alle clubs (een gedeeld stadion telt per club). Deel 2: juiste stadions van alle spelden.
    /// </summary>
    public static int KaartPoints(int right, int total) =>
        total <= 0 ? 0 : (int)Math.Floor((double)KaartPartPoints * Math.Clamp(right, 0, total) / total);
}

// ---------- Inhoud van de vragenbank (zoals in Data/questions/*.json) ----------

public record SnelvuurData(string Question, List<string> Options, int Correct);
public record CarriereData(string Answer, List<string> Aliases, List<string> Clubs);

/// <summary>
/// Eindstand: een eindklassement van de eerste naar de laatste (een competitie: de top 6; een groep: alle ploegen).
/// Kind: <see cref="QuestionRules.EindstandCompetitie"/>, <see cref="QuestionRules.EindstandEindronde"/> of
/// <see cref="QuestionRules.EindstandKwalificatie"/>. Decoys: lokkers voor de hulplijn, nooit een ploeg uit de tabel.
/// Note: wat bij de stand hoort ("na de play-offs"). Aliases van een ploeg: andere namen die ook goed zijn (de naam van nu na een fusie).
/// </summary>
public record EindstandData(string Competition, string Season, string Kind, List<EindstandPloeg> Rows, List<string> Decoys, string? Note = null);

public record EindstandPloeg(string Team, int Points, List<string>? Aliases = null);
public record NietBijData(string Prompt, List<string> Options, int Odd, string Explanation);
public record JaarData(string Event, int Year);
public record EmojiData(string Emojis, string Answer, List<string> Aliases, string Kind, string Explanation);
public record LineupPlayer(string Name, List<string> Aliases, string Position);
public record OpstellingData(string Title, string Team, List<LineupPlayer> Players);

/// <summary>Een spraakmakende transfer. Extra: nog een tip over de speler (zonder zijn naam).</summary>
public record WisselData(string Answer, List<string> Aliases, string When, string Fee, string From, string To, string Extra);

/// <summary>Een rugnummer met wie het droeg. Club: waar (en wanneer) hij dat nummer droeg.</summary>
public record RugnummerData(string Answer, List<string> Aliases, int Number, string Position, string Country, string Club, string Extra);

/// <summary>
/// Spelersfiche: een fiche zonder naam. Height in cm, Caps en Goals in A-interlands voor
/// Country, Club de huidige of laatste club. AsOf: bij een actieve speler (nog interlands of een transfer mogelijk) de datum
/// waarop interlands en club klopten; null = gestopt, dan verandert het fiche niet meer. Het is dezelfde "asOf" als de
/// peildatum van de vraag (<see cref="QuestionRules.MaxAgeDays"/>): de seeder en het admin-paneel houden ze gelijk.
/// </summary>
public record FicheData(string Answer, List<string> Aliases, int Height, int BirthYear, string Position, int Caps,
    int Goals, string Country, string Club, DateOnly? AsOf = null);

/// <summary>Spelersfiche: een veld van het fiche. Value null = nog dicht.</summary>
public record FicheVeld(string Label, string? Value);

/// <summary>Een getekend mannetje: Avatar is een avatar-id (bv. "debruyne") of een zelfgemaakte code ("c1:…").</summary>
public record MannetjeData(string Answer, List<string> Aliases, string Avatar, List<string> Clues);

/// <summary>
/// Close-up: een foto van Wikimedia Commons. Kind: <see cref="QuestionRules.CloseUpSpeler"/> of
/// <see cref="QuestionRules.CloseUpStadion"/>. Photo: de willekeurige id van het bestand in Data/photos (nooit een naam).
/// Author, License en Source (de Commons-pagina) staan pas na afloop in beeld: ze bevatten vaak de naam.
/// </summary>
public record CloseUpData(string Answer, List<string> Aliases, string Kind, string Photo, string Author, string License, string Source);

/// <summary>Close-up: de vermelding bij de foto, na afloop.</summary>
public record PhotoCredit(string Author, string License, string Source);

/// <summary>Op volgorde: een kaartje. Value (bv. "€ 115 mln" of "1986") wordt pas na afloop getoond.</summary>
public record VolgordeItem(string Label, string Value);

/// <summary>Op volgorde: de opdracht en de kaartjes in de juiste volgorde (de server husselt ze).</summary>
public record VolgordeData(string Question, List<VolgordeItem> Items);

/// <summary>
/// Kaart: een stadion met de club(s) die er thuis spelen (meer dan één bij een gedeeld stadion). Capacity: het aantal
/// plaatsen, als hint in de keuzelijst van deel 2.
/// </summary>
public record KaartStadion(string Stadium, string City, double Lat, double Lon, List<string> Clubs, int? Capacity = null);

/// <summary>
/// Kaart: één competitie op de kaart van een land (Country: ISO-code, zie <see cref="KaartProjection.Landen"/>; leeg = België).
/// De server schudt de spelden en geeft ze één voor één vrij.
/// </summary>
public record KaartData(string Question, string Competition, string Season, List<KaartStadion> Pins, string? Country = null)
{
    /// <summary>Het land van de kaart (ISO-code in hoofdletters); een kaart zonder land is een kaart van België.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Land => string.IsNullOrWhiteSpace(Country) ? QuestionRules.KaartDefaultCountry : Country.Trim().ToUpperInvariant();
}

/// <summary>
/// De Krant: een artikel. Text bevat de gaten als [[antwoord / ook goed : hint]] of, voor een getal, [[#69 : minuut]]
/// (met een stap: [[#115~5 : miljoen euro]]). Een lege lijn begint een nieuwe alinea. Kind: verslag, interview of dossier.
/// </summary>
public record KrantData(string Kind, string Headline, string Intro, string Text);

/// <summary>
/// De Krant: een stuk van een alinea zoals de speler het ziet. Gap = -1 is gewone tekst, anders een gat met een hint.
/// Filled: wat er al staat (een gevonden naam, of het getal dat je gokte). Na afloop ook Answer en Score (0..1).
/// </summary>
public record KrantPiece(string Text, int Gap = -1, string? Hint = null, bool IsNumber = false, string? Filled = null,
    string? Answer = null, double? Score = null);

/// <summary>Detectivedag: een verdachte. Key verwijst ernaar vanuit de verklaringen; Card is een korte regel (positie, periode).</summary>
public record DetectiveSuspect(string Key, string Name, string Card);

/// <summary>
/// Detectivedag: een getuigenverklaring, een voetbalfeit over de dader. Excludes: de verdachten (keys) die ze uitsluit, door
/// de redactie ingevuld en niet berekend. Explain: per uitgesloten verdachte waarom (voor het dossier achteraf).
/// </summary>
public record DetectiveClue(string Text, List<string> Excludes, Dictionary<string, string>? Explain = null);

/// <summary>
/// Detectivedag: één zaak. Story is het sjabloon (bv. "gestolen-trofee"), Intro het verhaaltje, Clues in vaste volgorde
/// van vaag naar scherp, Culprit de key van de dader en Solution de uitleg over de dader in het dossier.
/// </summary>
public record DetectiveData(string Story, string Title, string Intro, List<DetectiveSuspect> Suspects, string Culprit,
    List<DetectiveClue> Clues, string Solution);

/// <summary>Detectivedag: een verdachte zoals de speler hem ziet. Accused: al (fout) beschuldigd.</summary>
public record DetectiveCard(string Name, string Card, bool Accused);

/// <summary>
/// Detectivedag tijdens het spelen: de verdachten, de geopende verklaringen, hoeveel beschuldigingen je nog hebt en wat
/// de dader aanwijzen nu oplevert (PointsNext: na nog een verklaring; null als er geen meer is).
/// </summary>
public record DetectiveView(List<DetectiveCard> Suspects, List<string> Clues, int CluesTotal, int AccusationsLeft, int PointsNow,
    int? PointsNext);

/// <summary>Detectivedag, het dossier achteraf: per verdachte de eerste verklaring (1..n) die hem uitsloot, en waarom.</summary>
public record DetectiveVerdict(string Name, string Card, bool IsCulprit, bool Accused, int? Clue, string? Reason);

/// <summary>
/// De Makelaar: een eis van een club. Text staat op het scherm. Veld en Waarde (optioneel, zie
/// <see cref="QuestionRules.MakelaarVelden"/>) maken de eis controleerbaar tegen de spelersfiches; zonder is het een vrije
/// eis (bv. "speelde in de Serie A") die de redactie zelf nakijkt.
/// </summary>
public record MakelaarEis(string Text, string? Veld = null, string? Waarde = null);

/// <summary>
/// De Makelaar: een telefoontje. Answer: de enige speler uit de portefeuille die aan alle eisen voldoet. Decoy: de lokker
/// die aan bijna alle eisen voldoet (die valt eerst weg als je de scout belt). Why: korte uitleg voor na afloop.
/// </summary>
public record MakelaarCall(string Club, List<MakelaarEis> Eisen, string Answer, string? Decoy = null, string? Why = null);

/// <summary>De Makelaar: één ronde. Portfolio: de spelers (de server schudt ze); Calls in de volgorde waarin ze bellen.</summary>
public record MakelaarData(string Title, List<string> Portfolio, List<MakelaarCall> Calls);

/// <summary>De Makelaar: een kaart in de portefeuille. Sold: verkocht (juist of fout), Scouted: weggevallen door de scout.</summary>
public record MakelaarKaart(string Name, bool Sold, bool Scouted);

/// <summary>De Makelaar: een afgehandeld telefoontje. Answer: de juiste speler, enkel bij een foute deal.</summary>
public record MakelaarDeal(string Club, string Sold, bool Right, string? Answer);

/// <summary>
/// De Makelaar tijdens het spelen: de portefeuille (in de getoonde volgorde), het huidige telefoontje (Call 1..Calls; Club
/// null als alles afgehandeld is), de deals tot nu en of de scout nog kan. Nooit wie bij een open telefoontje past.
/// </summary>
public record MakelaarView(List<MakelaarKaart> Portfolio, string? Club, List<string> Eisen, int Call, int Calls,
    List<MakelaarDeal> Deals, bool ScoutAvailable, int PointsNow);

/// <summary>
/// Het Gat: een station van de carrière. Club null = het gat (tot na afloop). Loan: een huurbeurt, getekend als zijtak.
/// </summary>
public record GatStation(string? Club, string Years, bool Loan, bool IsGap);

/// <summary>
/// Het Gat tijdens het spelen: de speler, zijn stations en, als de hulplijn gevraagd is, de keuzes (de juiste ertussen,
/// in een vaste volgorde). Choices null = nog niet gevraagd. Ook het Carrièrepad gebruikt deze lijn: dan is Player null
/// tot na afloop (die moet je raden) en zijn er nog maar zoveel stations als de klok vrijgaf.
/// </summary>
public record GatView(string? Player, List<GatStation> Stations, List<string>? Choices);

/// <summary>Eindstand: een rij van de tabel. Team null = het gat (tot na afloop).</summary>
public record EindstandRij(int Place, string? Team, int Points, bool IsGap);

/// <summary>
/// Eindstand tijdens het spelen: de titel (competitie en seizoen, of de groep), een korte noot (bv. "na de play-offs"),
/// de rijen en, als de hulplijn gevraagd is, de keuzes. Choices null = nog niet gevraagd.
/// </summary>
public record EindstandView(string Title, string? Note, List<EindstandRij> Rows, List<string>? Choices);

/// <summary>
/// De Weegschaal: één maatstaf met per speler zijn getal (bv. interlands voor België). De server stelt er zelf de
/// weegschalen mee samen (zie Weegschalen.Compose). Question: de vraag op het scherm ("Wie heeft samen de meeste
/// interlands voor België?"); Unit: achter het getal ("interlands", "mln €").
/// </summary>
/// <summary>
/// De Groepschat: een verzonnen chat van een ploeg (backlog 050). Answer en Aliases: de ploeg. Season: het seizoen of
/// toernooi, Reveal: de groepsnaam na afloop ("🇧🇪 Rode Duivels – WK 2018"). Precies <see cref="QuestionRules.GroepschatMessages"/> berichten.
/// </summary>
public record GroepschatData(string Group, string Answer, List<string> Aliases, string Season, string Reveal, List<GroepschatBericht> Messages);

/// <summary>
/// De Groepschat: één bericht. Sender: een bijnaam of een rol. Who: wie achter een bijnaam zit (leeg bij een rol).
/// Nickname: <see cref="QuestionRules.GroepschatEcht"/> of <see cref="QuestionRules.GroepschatVerzonnen"/> (null bij een rol).
/// Fact: het feit achter het bericht, pas zichtbaar na afloop.
/// ReplyTo: het bericht (1 = het eerste) waarop dit antwoordt, zoals "antwoorden" in een chat-app; altijd een eerder bericht.
/// Reactions: emoji's onder het bericht met hoeveel leden ze gaven ({"😂": 3}); sfeer, nooit een hint.
/// </summary>
public record GroepschatBericht(string Sender, string? Who, string? Nickname, string Text, string Fact,
    int? ReplyTo = null, Dictionary<string, int>? Reactions = null);

/// <summary>
/// De Groepschat zoals de speler ze ziet: de groepsnaam en de berichten tot nu. Na afloop ook de echte ploeg (Reveal),
/// het feit bij elk bericht en wie achter elke bijnaam zit.
/// </summary>
public record ChatView(string Group, List<ChatBericht> Messages, string? Reveal = null);

/// <summary>
/// De Groepschat: een bericht op het scherm. Color: vaste kleur per afzender binnen de chat (0..5).
/// Reply: het geciteerde eerdere bericht (afzender en tekst, die de speler al zag). Reactions: emoji en aantal.
/// </summary>
public record ChatBericht(string Sender, string Text, int Color, string? Who = null, string? Fact = null,
    ChatCitaat? Reply = null, List<ChatReactie>? Reactions = null);

/// <summary>De Groepschat: een citaat bij een antwoord, met de kleur van wie het oorspronkelijke bericht stuurde.</summary>
public record ChatCitaat(string Sender, string Text, int Color);

public record ChatReactie(string Emoji, int Count);

public record WeegschaalData(string Question, string Unit, List<WeegschaalSpeler> Players);

public record WeegschaalSpeler(string Name, double Value);

/// <summary>De Weegschaal: een speler op een schaal. Value null tot de weegschaal gewogen is.</summary>
public record WeegschaalNaam(string Name, double? Value);

/// <summary>
/// De Weegschaal: één weegschaal. Totalen, de zwaarste kant (<see cref="QuestionRules.WeegschaalLeft"/> of
/// <see cref="QuestionRules.WeegschaalRight"/>), jouw keuze en je punten pas zodra ze gewogen is. Pick null = niet aan toe gekomen.
/// </summary>
public record WeegschaalSchaal(List<WeegschaalNaam> Left, List<WeegschaalNaam> Right,
    double? LeftTotal = null, double? RightTotal = null, int? Heavier = null, int? Pick = null, int? Points = null);

/// <summary>
/// De Weegschaal tijdens het spelen: de gewogen weegschalen (met getallen) en de huidige (enkel namen), nooit de volgende.
/// Scale: de huidige (1..Scales). AsOf: de peildatum van de getallen, als er nog actieve spelers bij zijn.
/// </summary>
public record WeegschaalView(string Unit, int Scale, int Scales, List<WeegschaalSchaal> Done, WeegschaalSchaal? Current,
    int PointsNow, string? AsOf);

/// <summary>
/// Koppelen: een thema met een pool van paren (bv. speler en rugnummer). De server trekt er per vraag
/// <see cref="QuestionRules.KoppelenPairs"/> uit (zie Koppelingen.Compose). Theme: het label boven de vraag ("Rugnummers").
/// LeftLabel/RightLabel: wat er in de kolommen staat ("Speler", "Rugnummer"). Numeric: de rechterkant is een getal; dan
/// staat de rechterkolom van klein naar groot en liggen twee getallen in een set minstens <see cref="MinGap"/> uit elkaar.
/// </summary>
public record KoppelenData(string Theme, string Question, string LeftLabel, string RightLabel, List<KoppelenPaar> Pairs,
    bool Numeric = false, double MinGap = 0);

/// <summary>Koppelen: één paar uit de pool. Sub: een klein regeltje onder het linkerkaartje (club, periode), mag leeg.</summary>
public record KoppelenPaar(string Left, string Right, string? Sub = null);

/// <summary>Koppelen: een kaartje zoals de speler het ziet.</summary>
public record KoppelenKaart(string Text, string? Sub = null);

/// <summary>
/// Koppelen: de twee kolommen in de volgorde op het scherm. Tijdens het spelen enkel de kaartjes. Na afloop ook Mine (per
/// kaartje links de index rechts die jij koos, <see cref="QuestionRules.KoppelenNone"/> = los; null = niets ingestuurd) en
/// Answer (per kaartje links de juiste index rechts).
/// </summary>
public record KoppelenView(string Theme, string LeftLabel, string RightLabel, List<KoppelenKaart> Left, List<KoppelenKaart> Right,
    List<int>? Mine = null, List<int>? Answer = null);

/// <summary>Een plaats in een opstelling zoals de speler hem ziet (Name null = nog in te vullen).</summary>
public record LineupSlot(string Position, string? Name, bool IsBlank);

/// <summary>
/// Lijst: een rij (bv. een jaartal). Answer verwijst naar een naam uit <see cref="LijstData.Names"/>; zonder Answer valt er
/// niets in te vullen en toont de rij Note (bv. "niet uitgereikt").
/// </summary>
public record LijstRij(string Label, string? Answer = null, string? Note = null);

/// <summary>Lijst: een naam die in de lijst staat, met wat ook goed is.</summary>
public record LijstNaam(string Name, List<string> Aliases);

/// <summary>
/// Lijst: de opdracht, de rijen in volgorde en de namen. Een naam die in meerdere rijen staat, vult ze allemaal en telt één keer.
/// Pogingen onthouden namen op hun plaats in Names: een gespeelde lijst verandert die volgorde niet meer.
/// </summary>
public record LijstData(string Question, List<LijstRij> Rows, List<LijstNaam> Names);

/// <summary>
/// Lijst: een rij zoals de speler ze ziet. Name: de gevonden naam, of de Note van een rij zonder antwoord (null = nog open).
/// Open: er valt iets in te vullen. Mine: na afloop, of jij die naam vond.
/// </summary>
public record LijstSlot(string Label, string? Name, bool Open, bool? Mine = null);

/// <summary>Kluts in de zestien: één letter. Fixed = staat al op de juiste plaats.</summary>
public record LetterTile(string Letter, bool Fixed);
