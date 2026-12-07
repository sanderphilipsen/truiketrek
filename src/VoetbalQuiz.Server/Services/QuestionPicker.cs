using Microsoft.EntityFrameworkCore;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Kiest de vragen: voor de daily en de specials (volgens het moeilijkheidsplan en de rotatie), voor een online
/// partijtje en voor een derby-wissel (willekeurig, nooit iets uit de daily van vandaag). Bewaart zelf niets:
/// de reeks aanmaken doet <see cref="QuizService"/>, een partijtje <see cref="MatchService"/>.
/// </summary>
public class QuestionPicker(QuizDbContext db, TimeProvider clock, ILogger<QuestionPicker>? logger = null)
{
    private DateOnly Today => QuizClock.Today(clock);

    /// <summary>De oudste peildatum die vandaag nog geldt: verouderde vragen en spelers (QuestionRules.IsStale) spelen niet.</summary>
    private DateOnly Fresh => QuestionRules.FreshFrom(Today);

    // ---------- Types ----------

    public async Task<HashSet<QuestionType>> DisabledTypesAsync() =>
        (await db.DisabledQuestionTypes.Select(d => d.Type).ToListAsync()).ToHashSet();

    /// <summary>De vraagtypes van een dag volgens de weekplanning (één type of een mix), zonder uitgeschakelde types.</summary>
    public async Task<List<QuestionType>> TypesForAsync(DateOnly date)
    {
        var row = await db.DailySchedule.SingleOrDefaultAsync(d => d.Day == date.DayOfWeek);
        return QuestionTypes.ResolveSchedule(row?.Type, row?.MixTypes, date.DayOfWeek, await DisabledTypesAsync());
    }

    /// <summary>De types van een special, zonder de uitgeschakelde (staan ze allemaal uit, dan toch de gekozen types).</summary>
    public async Task<List<QuestionType>> SpecialTypesAsync(SpecialEvent special) =>
        QuestionTypes.ResolveSpecial(special.Types, await DisabledTypesAsync());

    /// <summary>
    /// De types die nu aan staan en die je kan kiezen voor een online partijtje: geen solo-types
    /// (<see cref="QuestionTypeInfo.Alone"/>: De Zondag, Detectivedag, de kaart), want die vullen een hele dag.
    /// </summary>
    public async Task<List<QuestionType>> ActiveTypesAsync()
    {
        var disabled = await DisabledTypesAsync();
        return QuestionTypes.All.Where(t => !t.Alone).Select(t => t.Type).Where(t => !disabled.Contains(t)).ToList();
    }

    // ---------- Daily en specials ----------

    /// <summary>
    /// De vragen van de daily van <paramref name="date"/> volgens de weekplanning. Te weinig vragen van een type in de
    /// bank? Dan wordt het gewoon "Wie ben ik?". Null als er zelfs daarvoor te weinig spelers zijn.
    /// </summary>
    public async Task<List<DailyQuestion>?> BuildDailyAsync(DateOnly date)
    {
        // Een vraag die de admin op deze datum vastzette, gaat boven de weekplanning.
        if (await PinnedAsync(date) is { } pinned) return [pinned];
        var types = await TypesForAsync(date);
        // Een kaartdag: het land dat de admin in de weekplanning koos (null = willekeurig).
        var country = (await db.DailySchedule.SingleOrDefaultAsync(d => d.Day == date.DayOfWeek))?.KaartCountry;
        return await BuildMixAsync(types, null, kaartCountry: country)
               ?? await BuildAsync(QuestionType.WieBenIk, GameRules.QuestionsPerDay, null,
                   targets: Difficulty.Plan(GameRules.QuestionsPerDay), vrouwenLeft: QuestionRules.MaxVrouwenPerDay);
    }

    /// <summary>
    /// De vraag die de admin op <paramref name="date"/> vastzette, of null: geen, of ze mag niet (meer) spelen (afgewezen,
    /// niet goedgekeurd, verouderd, een type dat niet vastgezet kan worden). Dan geldt gewoon de weekplanning.
    /// </summary>
    private async Task<DailyQuestion?> PinnedAsync(DateOnly date)
    {
        var item = await db.DailyPins.Where(p => p.Date == date).Select(p => p.QuizItem).SingleOrDefaultAsync();
        if (item is null || !QuestionRules.CanPin(item.Type) || item.Status != PlayerStatus.Approved || (item.AsOf is { } asOf && asOf < Fresh))
        {
            if (item is not null) logger?.LogWarning("Vastgezette vraag {Id} op {Date} speelt niet: weekplanning gebruikt", item.Id, date);
            return null;
        }
        return new DailyQuestion { Type = item.Type, QuizItemId = item.Id, QuizItem = item };
    }

    /// <summary>De vragen van een special (thema en spelerspool van de special); null als een type te weinig vragen heeft.</summary>
    public async Task<List<DailyQuestion>?> BuildSpecialAsync(SpecialEvent special) =>
        await BuildMixAsync(await SpecialTypesAsync(special), special.Tag, await SpecialPoolAsync(special), kaartCountry: special.KaartCountry);

    /// <summary>
    /// Spelers voor de spelersvragen van een special (wie ben ik, kluts, counter): de handmatig gekozen spelers,
    /// anders iedereen met minstens één van de thema's (bv. "anderlecht,club-brugge").
    /// </summary>
    public async Task<List<Player>> SpecialPoolAsync(SpecialEvent special)
    {
        var fresh = Fresh;
        var query = db.Players.Where(p => p.Status != PlayerStatus.Rejected && (p.AsOf == null || p.AsOf >= fresh));
        if (special.PlayerIds.Count > 0) return await query.Where(p => special.PlayerIds.Contains(p.Id)).ToListAsync();
        if (special.Tag is null) return [];
        return (await query.ToListAsync()).Where(p => PlayerTags.Any(p.Tags, special.Tag)).ToList();
    }

    /// <summary>Waarom een special (nog) niet kan: te weinig spelers of vragen voor de gekozen mix.</summary>
    public async Task<List<string>> SpecialShortagesAsync(SpecialEvent special)
    {
        var problems = new List<string>();
        foreach (var (type, count) in QuestionTypes.Mix(await SpecialTypesAsync(special)))
        {
            var fromPlayers = QuestionTypes.Get(type).FromPlayers;
            var needed = QuestionTypes.ItemsFor(type, count);
            var approvedOnly = ApprovedOnly(type);
            var available = fromPlayers
                ? (await SpecialPoolAsync(special)).Count
                : await db.QuizItems.CountAsync(i => i.Type == QuestionTypes.Bank(type) && i.Status != PlayerStatus.Rejected && (i.AsOf == null || i.AsOf >= Fresh)
                    && (!approvedOnly || i.Status == PlayerStatus.Approved));
            if (available < needed)
                problems.Add($"{QuestionTypes.Get(type).Name}: {available} {(fromPlayers ? "spelers" : "vragen")} beschikbaar, {needed} nodig.");
        }
        return problems;
    }

    // ---------- Online ----------

    /// <summary>
    /// De vragen van een online partijtje (zoveel als de organisator koos, om beurten per type),
    /// of null als een type te weinig vragen heeft.
    /// Willekeurig gekozen en nooit iets uit de daily van vandaag (anders verklap je die).
    /// </summary>
    public async Task<List<DailyQuestion>?> BuildOnlineAsync(List<QuestionType> types, int questions)
    {
        var (pool, dailyItems, dailyNames) = await OnlinePoolAsync();
        return await BuildMixAsync(types, null, pool, dailyItems, questions, avoidNames: dailyNames);
    }

    /// <summary>
    /// Derby-wissel: één nieuwe vraag van dit type, niet uit de daily van vandaag en (zo mogelijk) nog niet in het partijtje gebruikt.
    /// Null als er geen vraag meer over is.
    /// </summary>
    public async Task<DailyQuestion?> BuildReplacementAsync(QuestionType type, IEnumerable<int> usedPlayers, IEnumerable<int> usedItems)
    {
        var (pool, dailyItems, dailyNames) = await OnlinePoolAsync();
        // Geen terugval op spelers die al in het partijtje zaten: liever geen wissel dan een vraag die iedereen al zag.
        var used = usedPlayers.ToHashSet();
        var part = await BuildAsync(type, 1, null, QuestionTypes.Get(type).FromPlayers ? pool.Where(p => !used.Contains(p.Id)).ToList() : null,
            used, [.. dailyItems, .. usedItems], avoidNames: dailyNames);
        return part?.FirstOrDefault();
    }

    /// <summary>
    /// Spelers en vragen voor online: alles behalve wat in de daily van vandaag zit, plus de namen die een fiche of
    /// makelaarsronde van de daily zou verklappen (<see cref="QuestionEngine.SpoilerNames"/>).
    /// </summary>
    private async Task<(List<Player> Pool, HashSet<int> DailyItems, HashSet<string> DailyNames)> OnlinePoolAsync()
    {
        var daily = await db.DailyQuestions.Include(q => q.QuizItem).Where(q => q.DailyChallenge.Date == Today).ToListAsync();
        var dailyPlayers = daily.SelectMany(QuestionContent.PlayersOf).ToHashSet();
        var dailyItems = daily.Where(q => q.QuizItemId != null).Select(q => q.QuizItemId!.Value).ToHashSet();
        var dailyNames = daily.Where(q => q.QuizItem is not null).SelectMany(q => QuestionEngine.SpoilerNames(q.Type, q.QuizItem!.Data)).ToHashSet();
        var fresh = Fresh;
        var pool = await db.Players.Where(p => p.Status != PlayerStatus.Rejected && (p.AsOf == null || p.AsOf >= fresh) && !dailyPlayers.Contains(p.Id)).ToListAsync();
        return (pool, dailyItems, dailyNames);
    }

    // ---------- Selectie ----------

    /// <summary>Stelt een reeks samen volgens <see cref="QuestionTypes.Mix"/>; null als een type te weinig vragen heeft.</summary>
    private async Task<List<DailyQuestion>?> BuildMixAsync(
        List<QuestionType> types, string? tag, List<Player>? playerPool = null, HashSet<int>? excludeItems = null, int? questions = null,
        string? kaartCountry = null, HashSet<string>? avoidNames = null)
    {
        var all = new List<DailyQuestion>();
        var usedPlayers = new HashSet<int>();
        // Namen die een fiche of makelaarsronde in deze reeks al toont: de volgende types vermijden ze (zie BuildAsync).
        var usedNames = new HashSet<string>(avoidNames ?? []);
        var mix = questions is { } n ? QuestionTypes.Mix(types, n) : QuestionTypes.Mix(types);
        // Daily en specials volgen het moeilijkheidsplan, verdeeld over de types; online kiest willekeurig.
        var plan = questions is null
            ? new Queue<int>(Difficulty.Plan(mix.Values.Sum()).OrderBy(_ => Random.Shared.Next()))
            : null;
        // Vrouwenvoetbal: hoogstens één vraag in de daily of een special met een ander thema (online kiest vrij).
        int? vrouwenLeft = plan is not null && !PlayerTags.Split(tag).Contains(QuestionRules.VrouwenTag) ? QuestionRules.MaxVrouwenPerDay : null;
        foreach (var (type, count) in mix)
        {
            var targets = plan is null ? null : Enumerable.Range(0, count).Select(_ => plan.Dequeue()).ToList();
            var part = await BuildAsync(type, count, tag, QuestionTypes.Get(type).FromPlayers ? playerPool : null, usedPlayers, excludeItems, targets,
                kaartCountry, vrouwenLeft, usedNames);
            if (part is null) return null;
            all.AddRange(part);
            usedNames.UnionWith(part.Where(q => q.QuizItem is not null).SelectMany(q => QuestionEngine.SpoilerNames(q.Type, q.QuizItem!.Data)));
            vrouwenLeft -= part.Count(IsVrouwen);
        }
        // Afwisselen tussen de types in plaats van ze te groeperen. Daily en specials lopen op van makkelijk naar moeilijk
        // (stabiel gesorteerd: binnen dezelfde moeilijkheid blijven de types afwisselen en de delen van een kaart op volgorde).
        var alternated = all.Select((q, i) => (q, i)).GroupBy(x => x.q.Type)
            .SelectMany(g => g.Select((x, n) => (x.q, n))).OrderBy(x => x.n).Select(x => x.q);
        return (plan is null ? alternated : alternated.OrderBy(QuizService.DifficultyOf)).ToList();
    }

    /// <summary>
    /// Stelt <paramref name="count"/> vragen van één type samen, of null als er te weinig zijn.
    /// <paramref name="usedPlayers"/>: spelers die al in deze reeks zitten (bv. bij een kluts) komen niet nog eens voor.
    /// <paramref name="targets"/>: de gewenste moeilijkheid per vraag (zie <see cref="Difficulty.Plan"/>); null = geen plan (online).
    /// </summary>
    private async Task<List<DailyQuestion>?> BuildAsync(
        QuestionType type, int count, string? tag, List<Player>? playerPool = null, HashSet<int>? usedPlayers = null,
        HashSet<int>? excludeItems = null, List<int>? targets = null, string? kaartCountry = null, int? vrouwenLeft = null,
        HashSet<string>? avoidNames = null)
    {
        if (QuestionTypes.Get(type).FromPlayers)
        {
            usedPlayers ??= [];
            var perQuestion = type == QuestionType.Counter ? QuestionRules.CounterPlayers : 1;
            // Counter: elke speler van de vraag krijgt de moeilijkheid van die vraag als doel.
            // Geen speelsters in een counter van de daily: één ervan tussen de mannen zou meteen opvallen.
            var players = await PickPlayersAsync(count * perQuestion, playerPool, usedPlayers,
                targets?.SelectMany(t => Enumerable.Repeat(t, perQuestion)).ToList(),
                type == QuestionType.Counter && vrouwenLeft is not null ? 0 : vrouwenLeft);
            if (players.Count < count * perQuestion) return null;
            usedPlayers.UnionWith(players.Select(p => p.Id));

            if (type == QuestionType.Counter)
                return players.Chunk(perQuestion).Select(chunk => chunk.OrderBy(p => p.Difficulty).ToList())
                    .Select(chunk => new DailyQuestion { Type = type, CounterPlayerIds = [.. chunk.Select(p => p.Id)], CounterPlayers = chunk })
                    .ToList();

            return players.OrderBy(p => p.Difficulty).ThenBy(_ => Random.Shared.Next())
                .Select(p => new DailyQuestion { Type = type, PlayerId = p.Id, Player = p }).ToList();
        }

        if (type == QuestionType.Kaart)
        {
            // Kaartdag: één kaart, gespeeld in twee delen (twee vragen op hetzelfde item): eerst de clubs, dan de stadions.
            if (await PickMapAsync(tag, kaartCountry, excludeItems) is not { } map) return null;
            return Enumerable.Range(1, QuestionRules.KaartParts)
                .Select(part => new DailyQuestion { Type = type, QuizItemId = map.Id, QuizItem = map, Part = part })
                .Take(count).ToList();
        }

        var items = await PickItemsAsync(type, count, tag, excludeItems, targets, vrouwenLeft, avoidNames);
        if (type == QuestionType.Weegschaal && items.Count < count && items.Count >= QuestionTypes.ItemsFor(type, count))
            return WeegschaalQuestions(items, count);
        if (type == QuestionType.Koppelen && items.Count < count && items.Count >= QuestionTypes.ItemsFor(type, count))
            return KoppelenQuestions(items, count);
        if (items.Count < count) return null;
        var questions = items.OrderBy(i => i.Difficulty).ThenBy(_ => Random.Shared.Next())
            .Select(i => new DailyQuestion
            {
                Type = type,
                QuizItemId = i.Id,
                QuizItem = i,
                Blanks = type == QuestionType.Opstelling ? QuestionEngine.PickBlanks(i) : [],
            })
            .ToList();
        if (type == QuestionType.Gat) await PlaceGatsAsync(questions, targets);
        if (type == QuestionType.Eindstand) PlaceEindstanden(questions, targets);
        // De Weegschaal: de weegschalen één keer samenstellen, met namen en getallen: zo krijgt iedereen dezelfde.
        if (type == QuestionType.Weegschaal)
            foreach (var q in questions)
                q.Choices = Weegschalen.Compose(QuestionEngine.Parse<WeegschaalData>(q.QuizItem!.Data), Random.Shared);
        // Koppelen: de paren en de volgorde op het scherm één keer trekken, met de teksten erbij: zo krijgt iedereen dezelfde.
        if (type == QuestionType.Koppelen)
            foreach (var q in questions)
                q.Choices = Koppelingen.Compose(QuestionEngine.Parse<KoppelenData>(q.QuizItem!.Data), Random.Shared);
        return questions;
    }

    /// <summary>
    /// De Weegschaal met te weinig maatstaven voor één per vraag: elke maatstaf draagt er dan hoogstens
    /// <see cref="QuestionRules.WeegschaalPerMaatstaf"/>, met telkens andere weegschalen (liefst zonder de spelers van zijn
    /// vorige vraag). Van makkelijk naar moeilijk, zoals de andere types.
    /// </summary>
    private static List<DailyQuestion> WeegschaalQuestions(List<QuizItem> items, int count)
    {
        var shown = new Dictionary<int, HashSet<string>>();
        return Enumerable.Range(0, count).Select(n => items[n % items.Count])
            .OrderBy(i => i.Difficulty).ThenBy(i => i.Id)
            .Select(i =>
            {
                var seen = shown.TryGetValue(i.Id, out var s) ? s : shown[i.Id] = [];
                var choices = Weegschalen.Compose(QuestionEngine.Parse<WeegschaalData>(i.Data), Random.Shared, seen);
                seen.UnionWith(Weegschalen.Decode(choices).SelectMany(x => x.Left.Concat(x.Right)).Select(p => p.Name));
                return new DailyQuestion { Type = QuestionType.Weegschaal, QuizItemId = i.Id, QuizItem = i, Choices = choices };
            })
            .ToList();
    }

    /// <summary>
    /// Koppelen met te weinig thema's voor één per ronde: elk thema draagt er dan hoogstens
    /// <see cref="QuestionRules.KoppelenPerThema"/>, en een tweede ronde van hetzelfde thema trekt liefst andere kaartjes links
    /// (zie <see cref="Koppelingen.Compose"/>). Van makkelijk naar moeilijk, zoals de andere types.
    /// </summary>
    private static List<DailyQuestion> KoppelenQuestions(List<QuizItem> items, int count)
    {
        var shown = new Dictionary<int, HashSet<string>>();
        return Enumerable.Range(0, count).Select(n => items[n % items.Count])
            .OrderBy(i => i.Difficulty).ThenBy(i => i.Id)
            .Select(i =>
            {
                var seen = shown.TryGetValue(i.Id, out var s) ? s : shown[i.Id] = [];
                var choices = Koppelingen.Compose(QuestionEngine.Parse<KoppelenData>(i.Data), Random.Shared, seen);
                seen.UnionWith(Koppelingen.Decode(choices).Left.Select(l => l.Text));
                return new DailyQuestion { Type = QuestionType.Koppelen, QuizItemId = i.Id, QuizItem = i, Choices = choices };
            })
            .ToList();
    }

    /// <summary>
    /// Eindstand: kiest per vraag het gat en de keuzes, één keer bij het samenstellen (zo krijgt iedereen hetzelfde). Met
    /// een moeilijkheidsplan krijgt elke vraag de plaats die haar het dichtst bij haar doel brengt; online een willekeurige.
    /// </summary>
    private static void PlaceEindstanden(List<DailyQuestion> questions, List<int>? targets)
    {
        var goals = targets?.Order().ToList();
        foreach (var (q, n) in questions.Select((q, n) => (q, n)))
        {
            var d = QuestionEngine.Parse<EindstandData>(q.QuizItem!.Data);
            var table = q.QuizItem.Difficulty;
            var gap = goals is not null && n < goals.Count
                ? Eindstanden.PickGap(d, table, goals[n], Random.Shared)
                : Eindstanden.PickGap(d, Random.Shared);
            q.Blanks = [gap];
            q.Choices = Eindstanden.PickChoices(d, gap, Random.Shared);
            q.Difficulty = QuestionRules.EindstandDifficulty(table, gap + 1);
        }
    }

    /// <summary>
    /// Het Gat: kiest per vraag het gat en de keuzes voor de hulplijn, met alle carrièrepaden als achtergrond (welke
    /// clubs bekend zijn, welke clubs naast elkaar voorkomen). Eén keer bij het samenstellen: zo krijgt iedereen hetzelfde.
    /// Met een moeilijkheidsplan (daily, specials) krijgt elke vraag het gat dat speler en club samen het dichtst bij haar
    /// doel brengt (de vragen staan, net als de doelen, van makkelijk naar moeilijk); online een gekende club.
    /// </summary>
    private async Task PlaceGatsAsync(List<DailyQuestion> questions, List<int>? targets)
    {
        var paths = (await db.QuizItems.Where(i => i.Type == QuestionType.Carriere && i.Status != PlayerStatus.Rejected)
                .Select(i => i.Data).ToListAsync())
            .Select(QuestionEngine.Parse<CarriereData>).ToList();
        var counts = HetGat.ClubCounts(paths);
        var goals = targets?.Order().ToList();
        foreach (var (q, n) in questions.Select((q, n) => (q, n)))
        {
            var d = QuestionEngine.Parse<CarriereData>(q.QuizItem!.Data);
            var player = q.QuizItem.Difficulty;
            var gap = goals is not null && n < goals.Count
                ? HetGat.PickGap(d, counts, player, goals[n], Random.Shared)
                : HetGat.PickGap(d, counts, Random.Shared);
            q.Blanks = [gap];
            q.Choices = HetGat.PickChoices(d, gap, paths, Random.Shared);
            q.Difficulty = QuestionRules.GatDifficulty(player, HetGat.ClubStars(d, gap, counts));
        }
    }

    /// <summary>
    /// Kiest de spelers die het langst geleden gevraagd werden (nooit gebruikt eerst), maximaal twee klassiekers.
    /// Goedgekeurde spelers eerst; te keuren spelers enkel als er niet genoeg goedgekeurde zijn.
    /// </summary>
    private async Task<List<Player>> PickPlayersAsync(int count, List<Player>? pool, HashSet<int> exclude, List<int>? targets = null,
        int? vrouwenLeft = null)
    {
        bool VrouwenOk(List<Player> picked, Player p) =>
            vrouwenLeft is not { } left || !QuestionRules.IsVrouwen(p.Tags) || picked.Count(x => QuestionRules.IsVrouwen(x.Tags)) < left;

        if (pool is not null)
        {
            // Een special: liefst spelers die nog niet in de reeks zitten; is de pool te klein, dan mag iemand terugkomen.
            var shuffled = pool.OrderBy(p => p.Status == PlayerStatus.Approved ? 0 : 1).ThenBy(_ => Random.Shared.Next()).ToList();
            if (targets is not null)
                return PickByPlan(shuffled, targets, p => p.Difficulty,
                    p => (exclude.Contains(p.Id) ? 2 : 0) + (p.Status == PlayerStatus.Approved ? 0 : 1), VrouwenOk);
            var fresh = shuffled.Where(p => !exclude.Contains(p.Id)).ToList();
            return (fresh.Count >= count ? fresh : fresh.Concat(shuffled.Where(p => exclude.Contains(p.Id)))).Take(count).ToList();
        }

        var lastUsed = (await db.DailyQuestions
                .Where(q => q.PlayerId != null)
                .Select(q => new { PlayerId = q.PlayerId!.Value, q.DailyChallenge.Date })
                .ToListAsync())
            .Select(x => (x.PlayerId, x.Date))
            // Ook de spelers uit een counter tellen mee voor de rotatie.
            .Concat((await db.DailyQuestions.Where(q => q.Type == QuestionType.Counter)
                    .Select(q => new { q.CounterPlayerIds, q.DailyChallenge.Date }).ToListAsync())
                .SelectMany(x => x.CounterPlayerIds.Select(id => (PlayerId: id, x.Date))))
            .GroupBy(x => x.PlayerId)
            .ToDictionary(g => g.Key, g => g.Max(x => x.Date));

        var freshFrom = Fresh;
        var candidates = (await db.Players.Where(p => p.Status != PlayerStatus.Rejected && (p.AsOf == null || p.AsOf >= freshFrom)).ToListAsync())
            .Where(p => !exclude.Contains(p.Id))
            .OrderBy(p => p.Status == PlayerStatus.Approved ? 0 : 1)
            .ThenBy(p => lastUsed.TryGetValue(p.Id, out var d) ? d : DateOnly.MinValue)
            .ThenBy(_ => Random.Shared.Next());

        if (targets is not null)
            return PickByPlan(candidates.ToList(), targets, p => p.Difficulty, p => p.Status == PlayerStatus.Approved ? 0 : 1,
                (picked, p) => (p.Era != QuestionRules.ClassicEra || picked.Count(x => x.Era == QuestionRules.ClassicEra) < QuestionRules.MaxClassicPerDay)
                               && VrouwenOk(picked, p));

        var picked = new List<Player>();
        foreach (var p in candidates)
        {
            if (p.Era == QuestionRules.ClassicEra && picked.Count(x => x.Era == QuestionRules.ClassicEra) >= QuestionRules.MaxClassicPerDay) continue;
            picked.Add(p);
            if (picked.Count == count) break;
        }
        return picked;
    }

    /// <summary>
    /// Vragen uit de bank: bij een special eerst die met het thema (ook als ze nog te keuren zijn), dan goedgekeurd eerst,
    /// dan langst niet gebruikt eerst. Zijn er te weinig themavragen, dan vullen gewone vragen aan.
    /// <paramref name="exclude"/> (online): deze vragen niet, en verder willekeurig, zodat de rotatie van de daily ongemoeid blijft.
    /// </summary>
    private async Task<List<QuizItem>> PickItemsAsync(QuestionType type, int count, string? tag, HashSet<int>? exclude = null,
        List<int>? targets = null, int? vrouwenLeft = null, HashSet<string>? avoidNames = null)
    {
        var lastUsed = exclude is not null ? new Dictionary<int, DateOnly>() : await db.DailyQuestions
            .Where(q => q.QuizItemId != null)
            .GroupBy(q => q.QuizItemId!.Value)
            .Select(g => new { Id = g.Key, LastUsed = g.Max(q => q.DailyChallenge.Date) })
            .ToDictionaryAsync(x => x.Id, x => x.LastUsed);

        var approvedOnly = ApprovedOnly(type);
        var fresh = Fresh;
        var bank = QuestionTypes.Bank(type);
        // Een vraag die later vastgezet is als daily, bewaren we voor die dag.
        var today = Today;
        var pinned = QuestionRules.CanPin(type)
            ? (await db.DailyPins.Where(p => p.Date > today).Select(p => p.QuizItemId).ToListAsync()).ToHashSet()
            : [];
        var ordered = (await db.QuizItems.Where(i => i.Type == bank && i.Status != PlayerStatus.Rejected && (i.AsOf == null || i.AsOf >= fresh)
                && (!approvedOnly || i.Status == PlayerStatus.Approved)).ToListAsync())
            .Where(i => exclude?.Contains(i.Id) != true && !pinned.Contains(i.Id))
            // Het Gat: enkel paden met een plaats die als gat kan (zie HetGat.Gaps).
            .Where(i => type != QuestionType.Gat || HetGat.Gaps(QuestionEngine.Parse<CarriereData>(i.Data)).Count > 0)
            // Eindstand: enkel geldige tabellen (een gat en genoeg lokkers, zie Eindstanden.Problems).
            .Where(i => type is not (QuestionType.Eindstand or QuestionType.Weegschaal or QuestionType.Koppelen) || QuestionEngine.Problems(type, i.Data).Count == 0)
            .OrderBy(i => PlayerTags.Any(i.Tags, tag) ? 0 : 1)
            .ThenBy(i => i.Status == PlayerStatus.Approved ? 0 : 1)
            .ThenBy(i => lastUsed.TryGetValue(i.Id, out var d) ? d : DateOnly.MinValue)
            .ThenBy(_ => Random.Shared.Next())
            .ToList();

        // Een fiche of makelaarsronde over een speler die de reeks (of online: de daily) al toont, liever niet. Zijn er te
        // weinig andere, dan toch: een reeks met een kleine verklapper is beter dan geen reeks. Carrièrepad en Het Gat
        // nooit: dat is hetzelfde pad twee keer, het ene verklapt het andere volledig.
        if (avoidNames is { Count: > 0 }
            && ordered.Where(i => !QuestionEngine.SpoilerNames(type, i.Data).Any(avoidNames.Contains)).ToList() is var clean
            && (clean.Count >= count || type is QuestionType.Carriere or QuestionType.Gat))
            ordered = clean;

        // Is het antwoord het onderwerp (zie QuestionRules.AnswerIsSubject), dan nooit twee keer dezelfde speler of club op één dag.
        string Subject(QuizItem i) =>
            QuestionRules.AnswerIsSubject(type)
                ? AnswerMatcher.Normalize(QuestionEngine.Describe(i.Type, i.Data).Answer)
                : i.Id.ToString();

        // Eindstand: hoogstens QuestionRules.EindstandMaxBuitenland buitenlandse tabellen, behalve die met het thema van de special.
        bool Buitenland(QuizItem i) =>
            type == QuestionType.Eindstand && QuestionRules.EindstandBuitenland(i.Tags) && !PlayerTags.Any(i.Tags, tag);
        bool RoomFor(List<QuizItem> picked, QuizItem i) =>
            !Buitenland(i) || picked.Count(Buitenland) < QuestionRules.EindstandMaxBuitenland;

        if (targets is not null)
        {
            List<QuizItem> Plan(bool apart) => PickByPlan(ordered, targets, i => i.Difficulty,
                i => (PlayerTags.Any(i.Tags, tag) ? 0 : 2) + (i.Status == PlayerStatus.Approved ? 0 : 1),
                (picked, i) => picked.All(p => Subject(p) != Subject(i) && (!apart || !QuestionEngine.KrantClash(p.Data, i.Data)))
                               && (vrouwenLeft is not { } left || !QuestionRules.IsVrouwen(i.Tags)
                                   || picked.Count(p => QuestionRules.IsVrouwen(p.Tags)) < left),
                // Eindstand: een buitenlandse tabel boven de grens enkel als er geen andere meer is (een volle reeks gaat voor).
                avoid: (picked, i) => !RoomFor(picked, i),
                margin: type == QuestionType.Krant ? QuestionRules.KrantDifficultyMargin : 0);
            // De Zondag: geen twee artikels die elkaars antwoorden tonen. Lukt dat niet (bv. een kleine special), dan toch.
            if (type != QuestionType.Krant) return Plan(apart: false);
            var apart = Plan(apart: true);
            return apart.Count >= targets.Count ? apart : Plan(apart: false);
        }

        var distinct = ordered.DistinctBy(Subject).ToList();
        if (type != QuestionType.Eindstand) return distinct.Take(count).ToList();
        // Online (geen plan): dezelfde grens, aangevuld met de rest als er te weinig Belgische tabellen zijn.
        var chosen = new List<QuizItem>();
        foreach (var i in distinct.Where(i => chosen.Count < count && RoomFor(chosen, i))) chosen.Add(i);
        return [.. chosen, .. distinct.Except(chosen).Take(count - chosen.Count)];
    }

    /// <summary>
    /// Kaart: een goedgekeurde, geldige kaart (<see cref="QuestionEngine.Problems"/> leeg: een oude kaart die niet meer aan de
    /// regels voldoet, wordt nooit gespeeld). De voorkeur, in deze volgorde:
    /// 1. het land dat de admin koos (<paramref name="country"/>);
    /// 2. anders de kaarten met het thema van de special (<paramref name="tag"/>), ook als dat het land van de vorige kaartdag is;
    /// 3. anders een ander land dan de vorige kaartdag;
    /// 4. anders alle kaarten.
    /// Daarbinnen eerst een ander land dan de vorige kaartdag, dan de langst niet gebruikte kaart. Null = geen kaart.
    /// </summary>
    private async Task<QuizItem?> PickMapAsync(string? tag, string? country, HashSet<int>? exclude)
    {
        var maps = new List<(QuizItem Item, string Land)>();
        foreach (var item in await db.QuizItems.Where(i => i.Type == QuestionType.Kaart && i.Status == PlayerStatus.Approved).ToListAsync())
        {
            if (exclude?.Contains(item.Id) == true) continue;
            // Eén kapotte of ongeldige rij legt de kaartdag niet plat: die kaart slaan we over.
            if (QuestionEngine.Problems(QuestionType.Kaart, item.Data) is [var problem, ..])
            {
                logger?.LogWarning("Kaart {Id} ({Key}) wordt overgeslagen: {Problem}", item.Id, item.Key, problem);
                continue;
            }
            maps.Add((item, QuestionEngine.Parse<KaartData>(item.Data).Land));
        }
        if (maps.Count == 0) return null;

        var played = await db.DailyQuestions.Where(q => q.Type == QuestionType.Kaart && q.QuizItemId != null)
            .Select(q => new { ItemId = q.QuizItemId!.Value, q.DailyChallenge.Date, QuestionId = q.Id }).ToListAsync();
        var lastUsed = played.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.Max(x => x.Date));
        var previousId = played.OrderByDescending(x => x.Date).ThenByDescending(x => x.QuestionId).Select(x => (int?)x.ItemId).FirstOrDefault();
        var previousLand = previousId is { } id ? LandOf(await db.QuizItems.FindAsync(id)) : null;

        var wanted = KaartProjection.Find(country)?.Code;
        List<(QuizItem Item, string Land)> themed = tag is null ? [] : maps.Where(m => PlayerTags.Any(m.Item.Tags, tag)).ToList();
        var pool = wanted is not null && maps.Any(m => m.Land == wanted) ? maps.Where(m => m.Land == wanted).ToList()
            : themed.Count > 0 ? themed
            : maps.Any(m => m.Land != previousLand) ? maps.Where(m => m.Land != previousLand).ToList()
            : maps;
        return pool.OrderBy(m => m.Land == previousLand ? 1 : 0)
            .ThenBy(m => lastUsed.TryGetValue(m.Item.Id, out var d) ? d : DateOnly.MinValue)
            .ThenBy(_ => Random.Shared.Next())
            .First().Item;
    }

    /// <summary>Gaat de vraag over vrouwenvoetbal (de speler, een speler van de counter of het item heeft het thema)?</summary>
    private static bool IsVrouwen(DailyQuestion q) =>
        QuestionRules.IsVrouwen(q.Player?.Tags ?? [])
        || q.CounterPlayers.Any(p => QuestionRules.IsVrouwen(p.Tags))
        || QuestionRules.IsVrouwen(q.QuizItem?.Tags ?? []);

    /// <summary>Het land van een kaart, of null als de kaart weg of niet te lezen is.</summary>
    private static string? LandOf(QuizItem? item)
    {
        if (item is null) return null;
        try { return QuestionEngine.Parse<KaartData>(item.Data).Land; }
        catch (System.Text.Json.JsonException) { return null; }
    }

    /// <summary>
    /// Een solo-type (<see cref="QuestionTypeInfo.Alone"/>: een artikel van De Zondag, een zaak, een kaart) enkel als het goedgekeurd is:
    /// het is een hele dag, een fout weegt dan te zwaar. Ook een makelaarsronde: die steunt op een gecontroleerde unieke toewijzing.
    /// En een close-up: de licentie en de foto zelf moeten nagekeken zijn voor hij publiek in beeld komt. En een eindstand:
    /// een verkeerde volgorde of een vergeten ploeg maakt de vraag onoplosbaar, en de ploegen liggen vast zodra ze gespeeld is.
    /// En een maatstaf van De Weegschaal: één fout getal kan een weegschaal omkeren.
    /// </summary>
    private static bool ApprovedOnly(QuestionType type) =>
        QuestionTypes.Get(type).Alone || type is QuestionType.Makelaar or QuestionType.CloseUp or QuestionType.Eindstand or QuestionType.Weegschaal;

    /// <summary>
    /// Kiest per gewenste moeilijkheid uit <paramref name="targets"/> één kandidaat: eerst de laagste <paramref name="tier"/>
    /// (thema, goedgekeurd), dan de moeilijkheid die het dichtst bij het doel ligt, dan de volgorde van <paramref name="candidates"/> (rotatie).
    /// Meer vragen van 1 of 5 sterren dan gepland komen er enkel in als er niets anders over is, net als een kandidaat
    /// die <paramref name="avoid"/> liever niet heeft (bv. een buitenlandse eindstand boven de grens).
    /// Geeft minder terug dan gevraagd als de kandidaten op zijn.
    /// <paramref name="margin"/>: zoveel sterren naast het doel tellen als raak, zodat daarbinnen de rotatie beslist
    /// (bv. De Zondag, zie <see cref="QuestionRules.KrantDifficultyMargin"/>).
    /// </summary>
    internal static List<T> PickByPlan<T>(IReadOnlyList<T> candidates, IReadOnlyList<int> targets,
        Func<T, int> difficulty, Func<T, int> tier, Func<List<T>, T, bool> allowed, Func<List<T>, T, bool>? avoid = null,
        int margin = 0) where T : class
    {
        var picked = new List<T>();
        var left = candidates.ToList();
        bool TooMany(T c) => difficulty(c) is Difficulty.Min or Difficulty.Max
                             && picked.Count(p => difficulty(p) == difficulty(c)) >= targets.Count(t => t == difficulty(c));

        // De opwarmer en de uitsmijter eerst, zodat het midden hun vragen niet opsnoept.
        foreach (var target in targets.OrderBy(t => t is Difficulty.Min or Difficulty.Max ? 0 : 1))
        {
            var choice = left.Select((c, index) => (c, index))
                .Where(x => allowed(picked, x.c))
                .OrderBy(x => avoid?.Invoke(picked, x.c) == true ? 1 : 0)
                .ThenBy(x => TooMany(x.c) ? 1 : 0)
                .ThenBy(x => tier(x.c))
                .ThenBy(x => Math.Max(0, Math.Abs(difficulty(x.c) - target) - margin))
                .ThenBy(x => x.index)
                .Select(x => x.c)
                .FirstOrDefault();
            if (choice is null) break;
            picked.Add(choice);
            left.Remove(choice);
        }
        return picked;
    }
}
