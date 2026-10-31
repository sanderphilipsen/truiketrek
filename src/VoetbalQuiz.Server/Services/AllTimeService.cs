using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Het all-time klassement (backlog 044): je gemiddelde per vraag × een bonus voor volume, met daily, specials en online
/// samen vanaf <see cref="MonthRules.AllTimeFrom"/>. De regels en getallen staan in <see cref="MonthRules"/>.
/// De stand beweegt elke dag; de pijltjes vergelijken met de stand aan het begin van vandaag. Wie op het einde van een
/// dag eerste stond, wordt vastgelegd in <see cref="AllTimeLeader"/> (de stat "dagen op 1").
/// <para>
/// Wat telt: van een afgesloten daily of special telt elke vraag zodra je er één van begon (niet gespeeld = 0), zodat je
/// moeilijke vragen niet kan laten liggen; van een lopende elke vraag die je begon (nog niet beantwoord = 0). Online telt
/// elke afgelopen vraag van een gespeelde wedstrijd met minstens twee spelers, voor iedereen die meedeed (niet beantwoord
/// of vertrokken = 0). Derbyvragen tellen enkel voor het minimum, niet voor het gemiddelde of de volumebonus.
/// </para>
/// </summary>
public class AllTimeService(QuizDbContext db, TimeProvider clock, MonthRankingService ranking, ResultsService results, IMemoryCache cache)
{
    private DateOnly Today => QuizClock.Today(clock);

    public async Task<AllTimeRanking> GetAsync(string userId)
    {
        var today = Today;
        if (!MonthRules.AllTimeOpen(today)) return new(MonthRules.AllTimeExplanation, []);

        // Ook hier vastleggen, zodat de nummer 1 van gisteren meteen na de dagwissel vastligt (niet pas bij een profiel).
        await SettleAsync();
        var data = await LoadAsync();
        var (now, tallies) = Standing(data, today, DateTime.MaxValue);
        var before = Standing(data, today, QuizDay.StartOfDayUtc(today)).Ranked.ToDictionary(s => s.UserId, s => s.Rank);
        var prizes = await PrizesAsync(today);
        var cards = await results.UserCardsAsync();
        var names = await db.Users.ToDictionaryAsync(u => u.Id, u => u.UserName!);

        var entries = now.Select(s =>
        {
            var p = prizes.GetValueOrDefault(s.UserId);
            return new AllTimeEntry(s.Rank, names.GetValueOrDefault(s.UserId, "?"), cards.GetValueOrDefault(s.UserId)?.AvatarId,
                cards.GetValueOrDefault(s.UserId)?.Level ?? 1, s.UserId == userId, s.Score, Shown(s.Tally.Questions),
                (int)Math.Round(100 * s.Tally.Average), p.Trophies, p.GoldenBalls,
                before.TryGetValue(s.UserId, out var previous) ? previous : null);
        }).ToList();

        int? mine = entries.Any(e => e.IsMe) ? null : Shown(tallies.GetValueOrDefault(userId).Questions);
        return new AllTimeRanking(MonthRules.AllTimeExplanation, entries, mine);
    }

    /// <summary>Hoeveel dagen een speler op het einde van de dag eerste stond in all-time.</summary>
    public async Task<int> DaysTopAsync(string userId)
    {
        await SettleAsync();
        return await db.AllTimeLeaders.CountAsync(l => l.UserId == userId);
    }

    /// <summary>
    /// Legt de nummer 1 vast van elke afgelopen dag vanaf <see cref="MonthRules.AllTimeFrom"/> die nog niet afgesloten werd.
    /// Zoals de Gouden Bal gebeurt dat bij het eerste verzoek dat het nodig heeft; de eerste keer worden alle dagen
    /// vanaf oktober 2026 in één keer berekend.
    /// </summary>
    public async Task SettleAsync()
    {
        var today = Today;
        var settled = (await db.AllTimeDays.Select(d => d.Date).ToListAsync()).ToHashSet();
        var open = new List<DateOnly>();
        for (var d = MonthRules.AllTimeFrom; d < today; d = d.AddDays(1))
            if (!settled.Contains(d)) open.Add(d);
        if (open.Count == 0) return;

        var data = await LoadAsync();
        var now = clock.GetUtcNow().UtcDateTime;
        var added = new List<object>();
        foreach (var day in open)
        {
            // De stand op het einde van die dag = aan het begin van de volgende.
            var next = day.AddDays(1);
            foreach (var s in Standing(data, next, QuizDay.StartOfDayUtc(next)).Ranked.TakeWhile(s => s.Rank == 1))
                added.Add(db.AllTimeLeaders.Add(new AllTimeLeader { Date = day, UserId = s.UserId, Score = s.Score }).Entity);
            added.Add(db.AllTimeDays.Add(new AllTimeDay { Date = day, SettledAt = now }).Entity);
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Enkel onze eigen rijen loslaten: de context is gedeeld met de rest van het verzoek.
            foreach (var entity in added) db.Entry(entity).State = EntityState.Detached;
            // Legde een gelijktijdig verzoek dezelfde dagen al vast, dan is er niets aan de hand; anders is het een echte fout.
            var done = (await db.AllTimeDays.Select(d => d.Date).ToListAsync()).ToHashSet();
            if (!open.All(done.Contains)) throw;
        }
    }

    // ---------- Rekenen ----------

    /// <summary>
    /// Wat een speler bij elkaar speelde: het aantal vragen (voor het minimum), het aantal dat telt voor de volumebonus
    /// (zonder derby: anders haal je volume door derby's te laten liggen), de som van de gewichten en de gewogen scores.
    /// </summary>
    public readonly record struct Tally(double Questions, double Volume, double Weight, double Shares)
    {
        /// <summary>Het eigen gewogen gemiddelde (0–1), zonder de trek naar het gemiddelde van iedereen.</summary>
        public double Average => Weight > 0 ? Shares / Weight : 0;

        public Tally Add(double questions, double volume, double weight, double share) =>
            new(Questions + questions, Volume + volume, Weight + weight, Shares + weight * share);
    }

    public record Row(int Rank, string UserId, int Score, Tally Tally);

    private sealed record DailyQuestionRow(int Id, int ChallengeId, QuestionType Type, DateOnly ClosesOn);
    private sealed record AttemptRow(string UserId, int QuestionId, int Points, DateTime StartedAt, DateTime? AnsweredAt);
    private sealed record OnlineQuestionRow(int Id, int MatchId, int Number, QuestionType Type, bool Derby, DateTime FinishedAt);

    private sealed record Data(
        List<DailyQuestionRow> Questions, List<AttemptRow> Attempts,
        List<OnlineQuestionRow> OnlineQuestions, ILookup<int, string> MatchPlayers, Dictionary<(int QuestionId, string UserId), int> OnlinePoints);

    /// <summary>Alles wat all-time nodig heeft, in één keer: daarmee rekenen we de stand op elk moment uit.</summary>
    private async Task<Data> LoadAsync()
    {
        var from = MonthRules.AllTimeFrom;
        var fromUtc = QuizDay.StartOfDayUtc(from);

        var questions = (await db.DailyQuestions
                .Where(q => q.DailyChallenge.Date >= from)
                .Select(q => new { q.Id, q.DailyChallengeId, q.Type, q.DailyChallenge.Date, End = (DateOnly?)q.DailyChallenge.SpecialEvent!.EndDate })
                .ToListAsync())
            // Een daily is afgesloten vanaf de dag erna, een special vanaf de dag na haar einddatum.
            .Select(q => new DailyQuestionRow(q.Id, q.DailyChallengeId, q.Type, (q.End ?? q.Date).AddDays(1)))
            .ToList();
        var attempts = (await db.Attempts
                .Where(a => a.DailyQuestion.DailyChallenge.Date >= from)
                .Select(a => new { a.UserId, a.DailyQuestionId, a.Points, a.StartedAt, a.AnsweredAt })
                .ToListAsync())
            .Select(a => new AttemptRow(a.UserId, a.DailyQuestionId, a.Points, a.StartedAt, a.AnsweredAt))
            .ToList();

        // Online: gespeelde wedstrijden met minstens twee spelers (ook wie vertrok telt als speler). Ook een gestarte
        // wedstrijd die stopte omdat iedereen vertrok: anders laat je een slechte wedstrijd verdwijnen door samen te vertrekken.
        var matches = db.Matches.Where(m => (m.Status == MatchStatus.Finished || (m.Status == MatchStatus.Cancelled && m.StartedAt != null))
                                            && m.FinishedAt >= fromUtc && m.Players.Count >= MatchRules.MinSeats);
        var onlineQuestions = (await db.MatchQuestions
                .Where(q => q.EndedAt != null && matches.Any(m => m.Id == q.MatchId))
                .Select(q => new { q.Id, q.MatchId, q.Number, q.Type, q.Match.Derby, q.Match.FinishedAt })
                .ToListAsync())
            .Select(q => new OnlineQuestionRow(q.Id, q.MatchId, q.Number, q.Type, q.Derby, q.FinishedAt!.Value))
            .ToList();
        var players = (await db.MatchPlayers
                .Where(p => matches.Any(m => m.Id == p.MatchId))
                .Select(p => new { p.MatchId, p.UserId })
                .ToListAsync())
            .ToLookup(p => p.MatchId, p => p.UserId);
        var answers = (await db.MatchAnswers
                .Where(a => a.MatchQuestion.EndedAt != null && matches.Any(m => m.Id == a.MatchQuestion.MatchId))
                .Select(a => new { a.MatchQuestionId, a.UserId, a.Points })
                .ToListAsync())
            .ToDictionary(a => (a.MatchQuestionId, a.UserId), a => a.Points);

        return new Data(questions, attempts, onlineQuestions, players, answers);
    }

    /// <summary>
    /// De stand op een bepaald moment: dailies en specials die afgesloten zijn vóór <paramref name="closedFrom"/> tellen
    /// volledig, en enkel wat vóór <paramref name="before"/> gespeeld werd telt. Live: (vandaag, nooit); aan het begin
    /// van vandaag: (vandaag, middernacht).
    /// </summary>
    private static (List<Row> Ranked, Dictionary<string, Tally> Tallies) Standing(Data data, DateOnly closedFrom, DateTime before)
    {
        var tallies = new Dictionary<string, Tally>();
        void Add(string userId, QuestionType type, int points, double questions, double volume, double weight)
        {
            var share = Math.Clamp((double)points / Math.Max(1, QuestionTypes.Get(type).MaxPoints), 0, 1);
            tallies[userId] = tallies.GetValueOrDefault(userId).Add(questions, volume, weight, share);
        }
        void AddDaily(string userId, QuestionType type, int points)
        {
            var w = QuestionTypes.PlayedWeight(type);
            Add(userId, type, points, w, w, w);
        }

        // Daily en specials. Een vraag van een solo-type telt mee als een deel van een volle dag (PlayedWeight).
        var questions = data.Questions.ToDictionary(q => q.Id);
        var byChallenge = data.Questions.ToLookup(q => q.ChallengeId);
        foreach (var mine in data.Attempts.Where(a => a.StartedAt < before && questions.ContainsKey(a.QuestionId))
                     .GroupBy(a => (a.UserId, questions[a.QuestionId].ChallengeId)))
        {
            var (userId, challengeId) = mine.Key;
            var all = byChallenge[challengeId].ToList();
            if (all[0].ClosesOn <= closedFrom)
            {
                var points = mine.ToDictionary(a => a.QuestionId, a => a.Points);
                foreach (var q in all) AddDaily(userId, q.Type, points.GetValueOrDefault(q.Id));
            }
            else
            {
                // Lopend: elke begonnen vraag telt, wat nog niet beantwoord is als 0 (zo levert een vraag laten
                // openstaan tijdens een special van meerdere dagen niets op).
                foreach (var a in mine)
                    AddDaily(userId, questions[a.QuestionId].Type, a.AnsweredAt < before ? a.Points : 0);
            }
        }

        // Online: hoogstens AllTimeOnlinePerDay vragen per speler per dag, in de volgorde waarin de wedstrijden eindigden.
        // Enkel de basisscore telt (geen positiebonus); een derby telt voor het aantal maar niet voor het gemiddelde.
        var perDay = new Dictionary<(string UserId, DateOnly Day), int>();
        foreach (var q in data.OnlineQuestions.Where(q => q.FinishedAt < before)
                     .OrderBy(q => q.FinishedAt).ThenBy(q => q.MatchId).ThenBy(q => q.Number))
        {
            var day = QuizClock.ToBrusselsDate(q.FinishedAt);
            foreach (var userId in data.MatchPlayers[q.MatchId])
            {
                var counted = perDay.GetValueOrDefault((userId, day));
                if (counted >= MonthRules.AllTimeOnlinePerDay) continue;
                perDay[(userId, day)] = counted + 1;
                Add(userId, q.Type, data.OnlinePoints.GetValueOrDefault((q.Id, userId)), 1, q.Derby ? 0 : 1, q.Derby ? 0 : MonthRules.AllTimeOnlineWeight);
            }
        }

        // Het gemiddelde van iedereen, waar wie weinig speelde naartoe getrokken wordt.
        var weight = tallies.Values.Sum(t => t.Weight);
        var average = weight > 0 ? tallies.Values.Sum(t => t.Shares) / weight : 0;

        var sorted = tallies.Where(t => t.Value.Questions >= MonthRules.AllTimeMinQuestions)
            .Select(t => (UserId: t.Key, Score: MonthRules.AllTimeScore(t.Value.Shares, t.Value.Weight, t.Value.Volume, average), Tally: t.Value))
            .OrderByDescending(s => s.Score).ThenByDescending(s => s.Tally.Questions).ThenBy(s => s.UserId, StringComparer.Ordinal)
            .ToList();
        var ranked = new List<Row>(sorted.Count);
        for (var i = 0; i < sorted.Count; i++)
        {
            // Gelijke score = gedeelde plaats, zoals in de maand.
            var rank = i > 0 && sorted[i - 1].Score == sorted[i].Score ? ranked[i - 1].Rank : i + 1;
            ranked.Add(new Row(rank, sorted[i].UserId, sorted[i].Score, sorted[i].Tally));
        }
        return (ranked, tallies);
    }

    /// <summary>Het aantal vragen zoals de speler het ziet (een artikel van De Zondag telt 2,5).</summary>
    private static int Shown(double questions) => (int)Math.Floor(questions);

    /// <summary>
    /// Bekers (top 3 van een maand) en Gouden Ballen (eerste) uit de afgesloten maanden, zoals de prijzenkast.
    /// Een afgesloten maand ligt vast, dus haar podium blijft een uur in de cache.
    /// </summary>
    private async Task<Dictionary<string, (int Trophies, int GoldenBalls)>> PrizesAsync(DateOnly today)
    {
        var prizes = new Dictionary<string, (int Trophies, int GoldenBalls)>();
        foreach (var (year, month) in MonthRules.AllTimeMonths(today))
        {
            var podium = await cache.GetOrCreateAsync(("alltime-podium", year, month), async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
                return MonthRankingService.Rank(await ranking.ComputeAsync(year, month))
                    .TakeWhile(e => e.Total > 0 && e.Rank <= MonthRules.PrizeZone)
                    .Select(e => (UserId: e.UserName, e.Rank)).ToList();
            }) ?? [];
            foreach (var (userId, rank) in podium)
            {
                var p = prizes.GetValueOrDefault(userId);
                prizes[userId] = (p.Trophies + 1, p.GoldenBalls + (rank == 1 ? 1 : 0));
            }
        }
        return prizes;
    }
}
