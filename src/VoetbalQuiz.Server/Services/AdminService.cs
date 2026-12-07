using Microsoft.EntityFrameworkCore;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>Beheer van de spelersdatabase en de specials (enkel voor admins).</summary>
public class AdminService(QuizDbContext db, QuestionPicker picker, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    // ---------- Spelers ----------

    public async Task<PlayerCounts> CountsAsync()
    {
        var byStatus = await db.Players.GroupBy(p => p.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        int Count(PlayerStatus s) => byStatus.FirstOrDefault(x => x.Key == s)?.Count ?? 0;
        return new PlayerCounts(Count(PlayerStatus.Review), Count(PlayerStatus.Approved), Count(PlayerStatus.Rejected));
    }

    public async Task<List<PlayerListItem>> ListAsync(PlayerStatus? status, string? search, string? tag)
    {
        var usage = await UsageAsync();
        var lastUsed = await LastUsedAsync();
        var players = await db.Players
            .Where(p => status == null || p.Status == status)
            .OrderBy(p => p.Name)
            .ToListAsync();

        var term = AnswerMatcher.Normalize(search);
        var today = QuizClock.Today(clock);
        return players
            .Where(p => term.Length == 0 || AnswerMatcher.Normalize(p.Name).Contains(term))
            .Where(p => string.IsNullOrEmpty(tag) || p.Tags.Contains(tag))
            .Select(p => new PlayerListItem(p.Id, p.Name, p.Status, p.Country, p.Competition, p.Era, p.Difficulty,
                p.Tags, p.Sources.Count, p.CheckedAt, usage.GetValueOrDefault(p.Id),
                lastUsed.TryGetValue(p.Id, out var last) ? last : null, p.ReviewNote, QuestionRules.IsStale(p.AsOf, today), p.AsOf))
            .ToList();
    }

    public async Task<PlayerEdit> GetAsync(int id)
    {
        var p = await db.Players.FindAsync(id) ?? throw new QuizException("Speler niet gevonden.");
        var usage = await UsageAsync();
        return new PlayerEdit(p.Id, p.Name, p.Answers, p.Country, p.Competition, p.Era, p.Difficulty, p.Hints,
            p.Sources, p.Tags, p.Status, p.ReviewNote, p.CheckedAt, p.UpdatedBy, usage.GetValueOrDefault(p.Id),
            await InPlayAsync(q => QuestionContent.PlayersOf(q).Contains(p.Id)), p.AsOf);
    }

    /// <summary>
    /// Waar een speler of vraag nu competitief gespeeld wordt: de daily van vandaag of een lopende special (null = nergens).
    /// Een vraag verwijst naar de speler of vraag zelf, dus een aanpassing verandert ook de lopende vraag; het admin-paneel
    /// waarschuwt daarom en vraagt bevestiging (aanpassen blijft toegelaten). Een reeks die nog niet aangemaakt is, telt niet.
    /// </summary>
    private async Task<string?> InPlayAsync(Func<DailyQuestion, bool> uses)
    {
        var today = QuizClock.Today(clock);
        var live = await db.DailyQuestions
            .Where(q => q.DailyChallenge.SpecialEventId == null
                ? q.DailyChallenge.Date == today
                : q.DailyChallenge.SpecialEvent!.StartDate <= today && today <= q.DailyChallenge.SpecialEvent.EndDate)
            .Include(q => q.DailyChallenge).ThenInclude(c => c.SpecialEvent)
            .ToListAsync();
        var where = live.Where(uses)
            .Select(q => q.DailyChallenge.SpecialEvent is { } s ? $"de special {s.Name}" : "de daily van vandaag")
            .Distinct().Order().ToList();
        return where.Count == 0 ? null : string.Join(" en ", where);
    }

    /// <summary>Nieuwe speler (id 0) of een bestaande bijwerken. Goedkeuren kan enkel met bronnen.</summary>
    public async Task<int> SaveAsync(PlayerEdit edit, string adminName)
    {
        var clean = Clean(edit);
        var problems = PlayerValidation.Problems(clean, clean.Status == PlayerStatus.Approved);
        if (problems.Count > 0) throw new QuizException(string.Join(" ", problems));

        if (await db.Players.AnyAsync(p => p.Name == clean.Name && p.Id != clean.Id))
            throw new QuizException("Er bestaat al een speler met deze naam.");

        var player = clean.Id == 0
            ? db.Players.Add(new Player { Name = clean.Name }).Entity
            : await db.Players.FindAsync(clean.Id) ?? throw new QuizException("Speler niet gevonden.");

        player.Name = clean.Name;
        player.Answers = clean.Answers;
        player.Country = clean.Country;
        player.Competition = clean.Competition;
        player.Era = clean.Era is QuestionRules.ClassicEra ? QuestionRules.ClassicEra : "modern";
        player.Difficulty = Difficulty.Clamp(clean.Difficulty);
        player.Hints = clean.Hints;
        player.Sources = clean.Sources;
        player.Tags = clean.Tags.Where(t => PlayerTags.All.Any(x => x.Key == t)).Distinct().ToList();
        player.Status = clean.Status;
        player.ReviewNote = clean.Status == PlayerStatus.Approved ? null : clean.ReviewNote;
        if (clean.Status == PlayerStatus.Approved) player.CheckedAt = DateOnly.FromDateTime(Now);
        player.AsOf = clean.AsOf;
        player.EditedInAdmin = true;
        player.UpdatedBy = adminName;

        await db.SaveChangesAsync();
        return player.Id;
    }

    private static PlayerEdit Clean(PlayerEdit e) => e with
    {
        Name = e.Name.Trim(),
        Answers = e.Answers.Select(a => a.Trim()).Where(a => a.Length > 0).Distinct().ToList(),
        Hints = e.Hints.Select(h => h.Trim()).ToList(),
        Sources = e.Sources.Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().ToList(),
        Country = e.Country.Trim(),
        Competition = e.Competition.Trim(),
        ReviewNote = string.IsNullOrWhiteSpace(e.ReviewNote) ? null : e.ReviewNote.Trim(),
    };

    private Task<Dictionary<int, DateOnly>> LastUsedAsync() =>
        db.DailyQuestions.Where(q => q.PlayerId != null)
            .GroupBy(q => q.PlayerId!.Value).Select(g => new { g.Key, Last = g.Max(q => q.DailyChallenge.Date) })
            .ToDictionaryAsync(x => x.Key, x => x.Last);

    private Task<Dictionary<int, int>> UsageAsync() =>
        db.DailyQuestions.Where(q => q.PlayerId != null)
            .GroupBy(q => q.PlayerId!.Value).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

    // ---------- Dashboard ----------

    public async Task<AdminDashboard> DashboardAsync(DateOnly today)
    {
        var feedback = await db.Feedback.GroupBy(f => f.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        var specials = await SpecialsAsync();
        var approved = await db.Players.Where(p => p.Status == PlayerStatus.Approved).ToListAsync();
        var tagCounts = PlayerTags.All.ToDictionary(t => t.Key, t => approved.Count(p => p.Tags.Contains(t.Key)));

        // Hoeveel dagen kan de daily nog zonder dat een speler terugkomt?
        var used = (await LastUsedAsync()).Keys.ToHashSet();
        var neverUsed = approved.Count(p => !used.Contains(p.Id));

        return new AdminDashboard(
            await CountsAsync(),
            feedback.Where(f => f.Key == FeedbackStatus.Nieuw).Sum(f => f.Count),
            feedback.Where(f => f.Key is FeedbackStatus.Nieuw or FeedbackStatus.Bekeken or FeedbackStatus.Gepland).Sum(f => f.Count),
            specials.Where(s => s.StartDate <= today && today <= s.EndDate).ToList(),
            specials.Where(s => s.StartDate > today).OrderBy(s => s.StartDate).ToList(),
            tagCounts,
            neverUsed / GameRules.QuestionsPerDay,
            await UserCountsAsync());
    }

    // ---------- Leden ----------

    public async Task<UserCounts> UserCountsAsync()
    {
        var now = Now;
        var seen = await db.Users.Where(u => u.DeletedAt == null).Select(u => u.LastSeenAt).ToListAsync();
        return new UserCounts(seen.Count, seen.Count(t => t >= now.AddDays(-1)), seen.Count(t => t >= now.AddDays(-7)));
    }

    /// <summary>Alle geregistreerde spelers: wie het laatst online was eerst, wie nog nooit gezien is onderaan (nieuwste eerst).</summary>
    public async Task<List<AdminUserItem>> UsersAsync(IReadOnlyCollection<string>? adminNames = null)
    {
        var users = await db.Users.Where(u => u.DeletedAt == null)
            .Select(u => new AdminUserItem(u.UserName!, u.AvatarId, u.CreatedAt, u.LastSeenAt, u.DeletionRequestedAt,
                u.Email, u.PasswordHash != null, db.UserLogins.Any(l => l.UserId == u.Id), false)).ToListAsync();
        // In het geheugen sorteren: PostgreSQL zet null bij aflopend sorteren vooraan, SQLite achteraan.
        return users
            .Select(u => u with { IsAdmin = adminNames?.Contains(u.UserName, StringComparer.OrdinalIgnoreCase) == true })
            .OrderByDescending(u => u.LastSeenAt ?? DateTime.MinValue).ThenByDescending(u => u.CreatedAt).ToList();
    }

    // ---------- Weekplanning ----------

    public async Task<ScheduleOverview> ScheduleAsync()
    {
        var stored = await db.DailySchedule.ToDictionaryAsync(d => d.Day);
        var days = QuestionTypes.Week.Select(d => stored.TryGetValue(d, out var row)
            ? new ScheduleDay(d, row.Type, row.MixTypes.Count > 1 ? row.MixTypes : null, row.KaartCountry)
            : new ScheduleDay(d, QuestionTypes.DefaultFor(d))).ToList();
        var disabled = await picker.DisabledTypesAsync();
        // Hoeveel vragen van elk type een week vraagt, zoals de dagen er werkelijk uitzien (mix, uitgeschakelde types).
        var weekly = days.SelectMany(d => QuestionTypes.Mix(QuestionTypes.ResolveDay(d.Planned, disabled)))
            .GroupBy(m => m.Key).ToDictionary(g => g.Key, g => g.Sum(m => m.Value));

        var items = await db.QuizItems.Select(i => new { i.Id, i.Type, i.Status }).ToListAsync();
        var usedItems = (await db.DailyQuestions.Where(q => q.QuizItemId != null).Select(q => q.QuizItemId!.Value).ToListAsync()).ToHashSet();
        var players = await db.Players.Select(p => new { p.Id, p.Status }).ToListAsync();
        var usedPlayers = (await db.DailyQuestions.Where(q => q.PlayerId != null).Select(q => q.PlayerId!.Value).ToListAsync()).ToHashSet();

        var stock = QuestionTypes.All.Select(info =>
        {
            // Kluts en counter putten uit dezelfde spelers als "Wie ben ik?".
            var (approved, review, neverUsed) = info.FromPlayers
                ? (players.Count(p => p.Status == PlayerStatus.Approved), players.Count(p => p.Status == PlayerStatus.Review),
                   players.Count(p => p.Status == PlayerStatus.Approved && !usedPlayers.Contains(p.Id)))
                : (items.Count(i => i.Type == QuestionTypes.Bank(info.Type) && i.Status == PlayerStatus.Approved),
                   items.Count(i => i.Type == QuestionTypes.Bank(info.Type) && i.Status == PlayerStatus.Review),
                   items.Count(i => i.Type == QuestionTypes.Bank(info.Type) && i.Status == PlayerStatus.Approved && !usedItems.Contains(i.Id)));
            var perWeek = QuestionTypes.ItemsFor(info.Type, weekly.GetValueOrDefault(info.Type));
            return new TypeStock(info.Type, approved, review, neverUsed, perWeek == 0 ? 0 : neverUsed / perWeek, perWeek);
        }).ToList();

        return new ScheduleOverview(days, stock, [.. disabled.Order()], await KaartMapsAsync(), await PinsAsync());
    }

    // ---------- Vastgezette dailies ----------

    /// <summary>De vastgezette dailies van vandaag en later, in volgorde van datum.</summary>
    public async Task<List<DailyPinInfo>> PinsAsync()
    {
        var today = QuizClock.Today(clock);
        var pins = await db.DailyPins.Include(p => p.QuizItem).Where(p => p.Date >= today).OrderBy(p => p.Date).ToListAsync();
        var dates = pins.Select(p => p.Date).ToList();
        var started = (await db.DailyChallenges.Where(c => c.SpecialEventId == null && dates.Contains(c.Date)).Select(c => c.Date).ToListAsync())
            .ToHashSet();
        return pins.Select(p => new DailyPinInfo(p.Date, p.QuizItemId, p.QuizItem.Type, QuestionEngine.Describe(p.QuizItem.Type, p.QuizItem.Data).Label,
            started.Contains(p.Date), p.CreatedBy, PinProblem(p.QuizItem, p.Date))).ToList();
    }

    /// <summary>Waarom een vastgezette vraag op <paramref name="date"/> niet zal spelen, of null. Zoals de picker.</summary>
    private static string? PinProblem(QuizItem item, DateOnly date) =>
        !QuestionRules.CanPin(item.Type) ? $"Een vraag van het type {QuestionTypes.Get(item.Type).Name} kan je niet vastzetten."
        : item.Status != PlayerStatus.Approved ? "Deze vraag is niet goedgekeurd."
        : QuestionRules.IsStale(item.AsOf, date) ? "De peildatum is dan verouderd: werk de vraag eerst bij."
        : null;

    /// <summary>
    /// Zet een vraag vast als daily van een datum (een andere vraag op die datum wordt vervangen). Kan niet voor een dag
    /// die voorbij of al aangemaakt is, niet op zondag (De Zondag), en enkel met een goedgekeurde vraag die dan nog geldt.
    /// </summary>
    public async Task PinAsync(DailyPinRequest req, string adminName)
    {
        var item = await db.QuizItems.FindAsync(req.QuizItemId) ?? throw new QuizException("Vraag niet gevonden.");
        if (PinProblem(item, req.Date) is { } problem) throw new QuizException(problem);
        if (!QuestionRules.CanPinOn(req.Date)) throw new QuizException("Zondag is altijd De Zondag: kies een andere dag.");
        await EnsureNotStartedAsync(req.Date);
        var other = await db.DailyPins.Where(p => p.QuizItemId == item.Id && p.Date >= QuizClock.Today(clock) && p.Date != req.Date)
            .Select(p => (DateOnly?)p.Date).FirstOrDefaultAsync();
        if (other is { } d) throw new QuizException($"Deze vraag staat al vast op {d:dd'/'MM'/'yyyy}.");

        var pin = await db.DailyPins.SingleOrDefaultAsync(p => p.Date == req.Date);
        if (pin is null) db.DailyPins.Add(pin = new DailyPin { Date = req.Date, CreatedBy = adminName });
        pin.QuizItemId = item.Id;
        pin.CreatedBy = adminName;
        pin.CreatedAt = Now;
        await db.SaveChangesAsync();
    }

    /// <summary>Haalt de vastgezette vraag van een datum weg: die dag geldt weer de weekplanning.</summary>
    public async Task UnpinAsync(DateOnly date)
    {
        await EnsureNotStartedAsync(date);
        await db.DailyPins.Where(p => p.Date == date).ExecuteDeleteAsync();
    }

    private async Task EnsureNotStartedAsync(DateOnly date)
    {
        if (date < QuizClock.Today(clock)) throw new QuizException("Die dag is al voorbij.");
        if (await db.DailyChallenges.AnyAsync(c => c.Date == date && c.SpecialEventId == null))
            throw new QuizException("De daily van die dag is al gestart: die ligt vast.");
    }

    /// <summary>Kaart: per land (ISO-code) hoeveel goedgekeurde kaarten er zijn; elk land met een kaart staat erin, ook met 0.</summary>
    public async Task<Dictionary<string, int>> KaartMapsAsync()
    {
        // Enkel kaarten die gespeeld kunnen worden: goedgekeurd en zonder problemen (zoals de picker).
        var maps = (await db.QuizItems.Where(i => i.Type == QuestionType.Kaart && i.Status == PlayerStatus.Approved).Select(i => i.Data).ToListAsync())
            .Where(data => QuestionEngine.Problems(QuestionType.Kaart, data).Count == 0)
            .Select(data => QuestionEngine.Parse<KaartData>(data).Land).ToList();
        return KaartProjection.Landen.ToDictionary(l => l.Code, l => maps.Count(m => m == l.Code));
    }

    /// <summary>Kaart: het gekozen land als geldige ISO-code, of null (willekeurig). Een onbekend land is een fout.</summary>
    private static string? KaartCountry(string? country) =>
        string.IsNullOrWhiteSpace(country) ? null
        : KaartProjection.Find(country)?.Code ?? throw new QuizException($"Er is geen kaart van land '{country}'.");

    public async Task SaveScheduleAsync(List<ScheduleDay> days)
    {
        // De solo-regel: De Krant of de kaart is een dag op zich, niet een type in een mix.
        if (days.Where(d => d.IsMix).Select(d => QuestionTypes.AloneProblem(d.Mix!)).FirstOrDefault(p => p is not null) is { } solo)
            throw new QuizException(solo);
        var stored = await db.DailySchedule.ToListAsync();
        foreach (var day in days)
        {
            var row = stored.FirstOrDefault(d => d.Day == day.Day);
            var mix = day.IsMix ? day.Mix!.Distinct().Order().ToList() : [];
            if (row is null) db.DailySchedule.Add(row = new DailyScheduleDay { Day = day.Day });
            row.Type = mix.Count > 0 ? mix[0] : day.Type;
            row.MixTypes = mix;
            // Het land van de kaart geldt enkel voor een kaartdag.
            row.KaartCountry = mix.Count == 0 && day.Type == QuestionType.Kaart ? KaartCountry(day.KaartCountry) : null;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Zet een vraagtype aan of uit voor de dailies en specials. Er moet altijd minstens één type aan staan dat geen
    /// solo-type is (<see cref="QuestionTypeInfo.Alone"/>): de terugval voor een dag of special waarvan alles uit staat, is een mix zonder solo-types.
    /// </summary>
    public async Task SetTypeEnabledAsync(QuestionType type, bool enabled)
    {
        var row = await db.DisabledQuestionTypes.SingleOrDefaultAsync(d => d.Type == type);
        if (enabled)
        {
            if (row is not null) db.DisabledQuestionTypes.Remove(row);
        }
        else if (row is null)
        {
            // Een solo-type (De Krant, de kaart) kan geen gewone dag maken: er moet een ander type aan blijven.
            var disabledRegular = (await db.DisabledQuestionTypes.Select(d => d.Type).ToListAsync()).Count(t => !QuestionTypes.Get(t).Alone);
            if (!QuestionTypes.Get(type).Alone && disabledRegular >= QuestionTypes.All.Count(t => !t.Alone) - 1)
                throw new QuizException("Er moet minstens één vraagtype aan staan.");
            db.DisabledQuestionTypes.Add(new DisabledQuestionType { Type = type });
        }
        await db.SaveChangesAsync();
    }

    // ---------- Vragenbank ----------

    public async Task<List<QuizItemListItem>> QuizItemsAsync(QuestionType? type, PlayerStatus? status, string? search)
    {
        var usage = await db.DailyQuestions.Where(q => q.QuizItemId != null)
            .GroupBy(q => q.QuizItemId!.Value)
            .Select(g => new { g.Key, Count = g.Count(), Last = g.Max(q => q.DailyChallenge.Date) })
            .ToDictionaryAsync(x => x.Key);
        var items = await db.QuizItems
            .Where(i => (type == null || i.Type == type) && (status == null || i.Status == status))
            .ToListAsync();

        var term = AnswerMatcher.Normalize(search);
        var today = QuizClock.Today(clock);
        return items.Select(i =>
            {
                var (label, answer) = QuestionEngine.Describe(i.Type, i.Data);
                var u = usage.GetValueOrDefault(i.Id);
                return new QuizItemListItem(i.Id, i.Type, label, answer, i.Status, i.Difficulty, i.Tags, i.Sources.Count,
                    i.CheckedAt, u?.Count ?? 0, u?.Last, i.ReviewNote, QuestionRules.IsStale(i.AsOf, today), i.AsOf);
            })
            .Where(i => term.Length == 0 || AnswerMatcher.Normalize(i.Label + " " + i.Answer).Contains(term))
            .OrderBy(i => i.Type).ThenBy(i => i.Label)
            .ToList();
    }

    public async Task<QuizItemEdit> QuizItemAsync(int id)
    {
        var i = await db.QuizItems.FindAsync(id) ?? throw new QuizException("Vraag niet gevonden.");
        var used = await db.DailyQuestions.CountAsync(q => q.QuizItemId == id);
        var lastUsed = await db.DailyQuestions.Where(q => q.QuizItemId == id).MaxAsync(q => (DateOnly?)q.DailyChallenge.Date);
        var today = QuizClock.Today(clock);
        var pinned = await db.DailyPins.Where(p => p.QuizItemId == id && p.Date >= today).OrderBy(p => p.Date).Select(p => p.Date).ToListAsync();
        return new QuizItemEdit(i.Id, i.Type, i.Data, i.Difficulty, i.Sources, i.Tags, i.Status, i.ReviewNote, i.CheckedAt, i.UpdatedBy, used,
            await InPlayAsync(q => q.QuizItemId == id), i.AsOf, lastUsed, pinned);
    }

    private static List<(string Answer, int? Number)> KrantGaps(string data) => QuestionEngine.KrantGaps(data);

    private static IEnumerable<string> DetectiveCast(string data) =>
        QuestionEngine.Parse<DetectiveData>(data) is var d ? d.Suspects.Select(s => s.Key).Append("dader:" + d.Culprit) : [];

    public async Task<int> SaveQuizItemAsync(QuizItemEdit edit, string adminName)
    {
        if (QuestionTypes.Get(edit.Type).FromPlayers)
            throw new QuizException($"Vragen van het type '{QuestionTypes.Get(edit.Type).Name}' komen uit de spelers: die beheer je bij Spelers.");
        var existing = edit.Id == 0 ? null : await db.QuizItems.FindAsync(edit.Id) ?? throw new QuizException("Vraag niet gevonden.");
        // Ongewijzigde inhoud: geen inhoudscontrole en geen nieuwe sleutel. Zo blijft een oude vraag die niet meer aan de regels
        // voldoet (bv. een kaart van 17 spelden) beheersbaar: afwijzen of de metadata aanpassen kan altijd. De picker speelt
        // zo'n kaart nooit (zie QuestionPicker).
        var unchanged = existing is not null && existing.Data == edit.Data;
        var problems = unchanged ? [] : QuestionEngine.Problems(edit.Type, edit.Data);
        var sources = edit.Sources.Select(s => s.Trim()).Where(s => Uri.TryCreate(s, UriKind.Absolute, out _)).Distinct().ToList();
        if (edit.Status == PlayerStatus.Approved && sources.Count == 0) problems.Add("Voeg minstens één bron (URL) toe voor je goedkeurt.");
        if (problems.Count > 0) throw new QuizException(string.Join(" ", problems));

        // De Krant: pogingen onthouden gaten op hun plaats. Is het artikel al gespeeld, dan mag de tekst nog bijgewerkt
        // worden (ook hints en wat ook goed is), maar niet welke gaten er zijn of wat erin hoort.
        if (edit.Type == QuestionType.Krant && edit.Id != 0 && await db.QuizItems.FindAsync(edit.Id) is { } played
            && await db.Attempts.AnyAsync(a => a.DailyQuestion.QuizItemId == edit.Id)
            && !KrantGaps(played.Data).SequenceEqual(KrantGaps(edit.Data)))
            throw new QuizException("Dit artikel is al gespeeld: de gaten (aantal, volgorde en antwoorden) kunnen niet meer wijzigen. Maak een nieuw artikel.");

        // Detectivedag: pogingen onthouden beschuldigde verdachten op hun plaats. Een gespeelde zaak houdt dus dezelfde
        // verdachten in dezelfde volgorde en dezelfde dader; verklaringen en teksten mogen nog bijgewerkt worden.
        if (edit.Type == QuestionType.Detective && edit.Id != 0 && await db.QuizItems.FindAsync(edit.Id) is { } solved
            && await db.Attempts.AnyAsync(a => a.DailyQuestion.QuizItemId == edit.Id)
            && !DetectiveCast(solved.Data).SequenceEqual(DetectiveCast(edit.Data)))
            throw new QuizException("Deze zaak is al gespeeld: de verdachten (volgorde) en de dader kunnen niet meer wijzigen. Maak een nieuwe zaak.");

        // De Makelaar: pogingen onthouden spelers op hun plaats in de portefeuille. Een ronde in een reeks (daily of online) houdt dezelfde
        // portefeuille en dezelfde antwoorden; eisen, clubs en uitleg mogen nog bijgewerkt worden.
        if (edit.Type == QuestionType.Makelaar && edit.Id != 0 && await db.QuizItems.FindAsync(edit.Id) is { } round
            && (await db.DailyQuestions.AnyAsync(q => q.QuizItemId == edit.Id) || await db.MatchQuestions.AnyAsync(q => q.QuizItemId == edit.Id))
            && !QuestionEngine.MakelaarCast(round.Data).SequenceEqual(QuestionEngine.MakelaarCast(edit.Data)))
            throw new QuizException("Deze ronde zit al in een reeks: de portefeuille en de antwoorden kunnen niet meer wijzigen. Maak een nieuwe ronde.");

        // Eindstand: het gat van een reeks is een plaats in de tabel. Een tabel in een reeks houdt dezelfde ploegen in dezelfde
        // volgorde; punten, lokkers en noot mogen nog bijgewerkt worden.
        if (edit.Type == QuestionType.Eindstand && edit.Id != 0 && await db.QuizItems.FindAsync(edit.Id) is { } stand
            && (await db.DailyQuestions.AnyAsync(q => q.QuizItemId == edit.Id) || await db.MatchQuestions.AnyAsync(q => q.QuizItemId == edit.Id))
            && !QuestionEngine.EindstandCast(stand.Data).SequenceEqual(QuestionEngine.EindstandCast(edit.Data)))
            throw new QuizException("Deze eindstand zit al in een reeks: de ploegen en hun volgorde kunnen niet meer wijzigen. Maak een nieuwe tabel.");

        var key = unchanged ? existing!.Key : QuestionEngine.KeyFor(edit.Type, edit.Data);
        if (!unchanged && await db.QuizItems.AnyAsync(i => i.Type == edit.Type && i.Key == key && i.Id != edit.Id))
            throw new QuizException("Deze vraag bestaat al.");

        var item = existing ?? db.QuizItems.Add(new QuizItem { Type = edit.Type, Key = key, Data = edit.Data }).Entity;

        // Een kaart die al in een reeks zit, verandert niet meer van spelden of clubs: de pogingen bewaren posities in de
        // geschudde volgorde (QuestionEngine.KaartOrder), en die hangt van de spelden af. Status, bronnen en thema's mogen wel,
        // en ook wat de antwoorden niet raakt (capaciteit, stad, coördinaten).
        if (item.Type == QuestionType.Kaart && item.Id != 0 && item.Data != edit.Data
            && !QuestionEngine.KaartAnswers(item.Data).SequenceEqual(QuestionEngine.KaartAnswers(edit.Data))
            && await db.DailyQuestions.AnyAsync(q => q.QuizItemId == item.Id))
            throw new QuizException("Deze kaart is al gespeeld: de spelden en clubs kunnen niet meer wijzigen. Maak een nieuwe kaart (bv. voor een nieuw seizoen).");

        item.Key = key;
        item.Data = edit.Data;
        item.Difficulty = Difficulty.Clamp(edit.Difficulty);
        item.Sources = sources;
        item.Tags = edit.Tags.Where(t => PlayerTags.All.Any(x => x.Key == t)).Distinct().ToList();
        item.Status = edit.Status;
        item.ReviewNote = edit.Status == PlayerStatus.Approved ? null : edit.ReviewNote;
        if (edit.Status == PlayerStatus.Approved) item.CheckedAt = DateOnly.FromDateTime(Now);
        item.AsOf = QuestionEngine.AsOfFor(edit.Type, edit.Data, edit.AsOf);
        item.EditedInAdmin = true;
        item.UpdatedBy = adminName;
        await db.SaveChangesAsync();
        return item.Id;
    }

    // ---------- Specials ----------

    public async Task<List<SpecialAdminItem>> SpecialsAsync()
    {
        var specials = await db.SpecialEvents.OrderByDescending(s => s.StartDate).ToListAsync();
        var started = (await db.DailyChallenges.Where(c => c.SpecialEventId != null)
            .Select(c => c.SpecialEventId!.Value).ToListAsync()).ToHashSet();
        var participants = await db.Attempts
            .Where(a => a.DailyQuestion.DailyChallenge.SpecialEventId != null)
            .GroupBy(a => a.DailyQuestion.DailyChallenge.SpecialEventId!.Value)
            .Select(g => new { SpecialId = g.Key, Count = g.Select(a => a.UserId).Distinct().Count() })
            .ToDictionaryAsync(x => x.SpecialId, x => x.Count);

        var result = new List<SpecialAdminItem>();
        foreach (var s in specials)
        {
            var pool = (await picker.SpecialPoolAsync(s)).Count;
            result.Add(new SpecialAdminItem(s.Id, s.Theme, s.Name, s.Icon, s.StartDate, s.EndDate, s.Tag, pool,
                started.Contains(s.Id), participants.GetValueOrDefault(s.Id), s.Types));
        }
        return result;
    }

    public async Task<SpecialEdit> GetSpecialAsync(int id)
    {
        var s = await db.SpecialEvents.FindAsync(id) ?? throw new QuizException("Special niet gevonden.");
        return new SpecialEdit(s.Id, s.Theme, s.Name, s.Icon, s.Description, s.StartDate, s.EndDate, s.Tag, s.PlayerIds, s.Types, s.KaartCountry);
    }

    public async Task<int> SaveSpecialAsync(SpecialEdit edit)
    {
        if (string.IsNullOrWhiteSpace(edit.Name)) throw new QuizException("Geef de special een naam.");
        if (edit.EndDate < edit.StartDate) throw new QuizException("De einddatum ligt voor de startdatum.");
        if (PlayerTags.Split(edit.Tag).Any(tag => PlayerTags.All.All(t => t.Key != tag))) throw new QuizException("Onbekend thema.");
        edit = edit with { Tag = PlayerTags.Join(PlayerTags.Split(edit.Tag)) };

        var special = edit.Id == 0
            ? db.SpecialEvents.Add(new SpecialEvent { Theme = edit.Theme, Name = edit.Name, CreatedAt = Now }).Entity
            : await db.SpecialEvents.FindAsync(edit.Id) ?? throw new QuizException("Special niet gevonden.");

        var locked = special.Id != 0 && await db.DailyChallenges.AnyAsync(c => c.SpecialEventId == special.Id);
        var types = (edit.Types ?? []).Distinct().ToList();
        if (QuestionTypes.AloneProblem(types) is { } solo) throw new QuizException(solo);
        // Het land van de kaart geldt enkel voor een kaartspecial.
        var kaartCountry = types.Contains(QuestionType.Kaart) ? KaartCountry(edit.KaartCountry) : null;
        if (locked && (special.Tag != edit.Tag || !special.PlayerIds.SequenceEqual(edit.PlayerIds) || special.StartDate != edit.StartDate
                       || !special.Types.SequenceEqual(types) || special.KaartCountry != kaartCountry))
            throw new QuizException("Deze special wordt al gespeeld: enkel de naam, beschrijving, icoon en einddatum kunnen nog wijzigen.");

        special.Theme = edit.Theme;
        special.Name = edit.Name.Trim();
        special.Icon = SpecialIcons.Normalize(edit.Icon);
        special.Description = edit.Description?.Trim() ?? "";
        special.StartDate = edit.StartDate;
        special.EndDate = edit.EndDate;
        special.Tag = edit.Tag;
        special.PlayerIds = edit.PlayerIds.Distinct().ToList();
        special.Types = types;
        special.KaartCountry = kaartCountry;

        var shortages = await picker.SpecialShortagesAsync(special);
        if (shortages.Count > 0) throw new QuizException("Niet genoeg vragen: " + string.Join(" ", shortages));

        await db.SaveChangesAsync();
        return special.Id;
    }

    public async Task DeleteSpecialAsync(int id)
    {
        if (await db.DailyChallenges.AnyAsync(c => c.SpecialEventId == id))
            throw new QuizException("Deze special is al gespeeld en kan niet meer verwijderd worden.");
        var special = await db.SpecialEvents.FindAsync(id);
        if (special is not null)
        {
            db.SpecialEvents.Remove(special);
            await db.SaveChangesAsync();
        }
    }
}
