using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>Dagwinnaars, klassementen en statistieken.</summary>
public class ResultsService(QuizDbContext db, TimeProvider clock, IMemoryCache cache)
{
    private DateOnly Today => QuizClock.Today(clock);

    /// <summary>
    /// Eén beantwoorde vraag, plat gemaakt voor berekeningen. Correction: een VAR-correctie (<see cref="ScoreCorrection"/>),
    /// geen echte vraag: telt enkel mee voor de punten, niet als gespeelde, juiste of halfjuiste vraag.
    /// </summary>
    private record Row(
        string UserId, string UserName, int ChallengeId, DateOnly Date, string? PlayerName,
        int Points, bool Correct, int WrongGuesses, DateTime StartedAt, DateTime AnsweredAt, QuestionType Type, bool Guessed,
        bool Correction = false);

    /// <summary>Totaal van één gebruiker op één dag.</summary>
    private record DayTotal(
        string UserId, string UserName, int ChallengeId, DateOnly Date,
        int Points, int Correct, int Wrong, DateTime FinishedAt, int Partial = 0);

    /// <summary>Beantwoorde vragen. Specials tellen standaard niet mee: de daily-klassementen blijven apart.</summary>
    private Task<List<Row>> RowsAsync(Expression<Func<Attempt, bool>> filter, bool includeSpecials = false) =>
        db.Attempts
            .Where(a => a.AnsweredAt != null)
            .Where(a => includeSpecials || a.DailyQuestion.DailyChallenge.SpecialEventId == null)
            .Where(filter)
            .Select(a => new Row(
                a.UserId, a.User.UserName!, a.DailyQuestion.DailyChallengeId, a.DailyQuestion.DailyChallenge.Date,
                a.DailyQuestion.Player != null ? a.DailyQuestion.Player.Name : null, a.Points, a.Correct, a.WrongGuesses, a.StartedAt, a.AnsweredAt!.Value,
                a.DailyQuestion.Type, a.LastGuess != null))
            .ToListAsync();

    /// <summary>
    /// Beantwoorde vragen plus de VAR-correcties op dezelfde reeksen. Correcties bestaan enkel op de gewone daily.
    /// <paramref name="corrections"/> kiest welke correcties meetellen (bv. enkel die van vóór de dag afgesloten werd).
    /// </summary>
    private async Task<List<Row>> RowsAsync(Expression<Func<Attempt, bool>> filter,
        Expression<Func<ScoreCorrection, bool>> corrections, bool includeSpecials = false)
    {
        var rows = await RowsAsync(filter, includeSpecials);
        rows.AddRange(await db.ScoreCorrections
            .Where(corrections)
            .Select(c => new Row(
                c.UserId, c.User.UserName!, c.DailyChallengeId, c.DailyChallenge.Date, null,
                c.Points, false, 0, c.CreatedAt, c.CreatedAt, QuestionType.WieBenIk, false, true))
            .ToListAsync());
        return rows;
    }

    /// <summary>
    /// Een dag is nooit meer dan <see cref="QuestionTypes.DayMaxPoints"/> waard, ook niet met een VAR-correctie erbij (bv. als
    /// iemand na de correctie nog verder speelde). Wie klaar was, bepalen de echte antwoorden; de correctie zelf niet.
    /// </summary>
    private static IEnumerable<DayTotal> DayTotals(IEnumerable<Row> rows) =>
        rows.GroupBy(r => (r.UserId, r.ChallengeId)).Select(g =>
        {
            var played = g.Where(r => !r.Correction).ToList();
            return new DayTotal(
                g.Key.UserId, g.First().UserName, g.Key.ChallengeId, g.First().Date,
                Math.Min(g.Sum(r => r.Points), played.Count < g.Count() ? QuestionTypes.DayMaxPoints : int.MaxValue),
                played.Count(r => r.Correct), played.Sum(r => r.WrongGuesses),
                played.Count > 0 ? played.Max(r => r.AnsweredAt) : g.Max(r => r.AnsweredAt),
                played.Count(r => QuestionRules.IsPartial(r.Correct, r.Points, r.Type)));
        });

    /// <summary>
    /// Volgorde van een dag (zie <see cref="DayScore"/>): punten, dan meer juist, dan minder fout,
    /// en dan wie het eerst klaar was. Zo is er altijd precies één dagwinnaar.
    /// </summary>
    private static List<DayTotal> RankDay(IEnumerable<DayTotal> totals) =>
        totals.OrderBy(t => new DayScore(t.Points, t.Correct, t.Wrong))
            .ThenBy(t => t.FinishedAt)
            .ToList();

    /// <summary>Een plaats in het klassement van een daily of special.</summary>
    public record DayStanding(string UserId, int Points, int Correct, int Wrong);

    /// <summary>Het klassement van elk van deze reeksen (daily of special; zelfde volgorde als het dagklassement), per reeks.</summary>
    public async Task<Dictionary<int, List<DayStanding>>> DayStandingsAsync(ICollection<int> challengeIds)
    {
        var rows = await RowsAsync(a => challengeIds.Contains(a.DailyQuestion.DailyChallengeId),
            c => challengeIds.Contains(c.DailyChallengeId), includeSpecials: true);
        return DayTotals(rows).GroupBy(t => t.ChallengeId).ToDictionary(g => g.Key,
            g => RankDay(g).Select(t => new DayStanding(t.UserId, t.Points, t.Correct, t.Wrong)).ToList());
    }

    // ---------- Nagespeeld in de academie (backlog 037) ----------

    /// <summary>
    /// Een nagespeelde plaats: de eerste trainingsrun van iemand die de reeks nooit echt speelde. "Eerste" is de run waarin hij het eerst
    /// een vraag startte (een lege run telt niet: die wordt hergebruikt). Ook onafgewerkt telt ze, met de punten tot dan: anders kan je de
    /// vragen bekijken, stoppen en daarna met de antwoorden in je hoofd in het klassement komen.
    /// </summary>
    public record Replay(int RunId, string UserId, string UserName, int Points, int Correct, int Wrong);

    /// <summary>
    /// De nagespeelde plaatsen per reeks, in de volgorde van <see cref="DayScore"/>. Enkel voor de weergave: dagwinnaar, podium,
    /// maandklassement en XP lezen alleen <see cref="QuizDbContext.Attempts"/>, en zien dit dus nooit.
    /// </summary>
    public async Task<Dictionary<int, List<Replay>>> ReplaysAsync(ICollection<int> challengeIds)
    {
        // Wie de echte reeks ooit begon (ook zonder één vraag af te sluiten, bv. vlak voor middernacht), zag de tips al: die speelde echt.
        var real = (await db.Attempts
                .Where(a => challengeIds.Contains(a.DailyQuestion.DailyChallengeId))
                .Select(a => new { a.UserId, a.DailyQuestion.DailyChallengeId })
                .Distinct()
                .ToListAsync())
            .Select(a => (a.UserId, a.DailyChallengeId)).ToHashSet();
        var runs = await db.TrainingRuns
            .Where(r => challengeIds.Contains(r.DailyChallengeId) && r.Attempts.Any())
            .Select(r => new
            {
                r.Id, r.UserId, r.User.UserName, r.DailyChallengeId, First = r.Attempts.Min(a => a.StartedAt),
                Points = r.Attempts.Sum(a => a.Points), Correct = r.Attempts.Count(a => a.Correct), Wrong = r.Attempts.Sum(a => a.WrongGuesses),
            })
            .ToListAsync();
        return runs
            .Where(r => !real.Contains((r.UserId, r.DailyChallengeId)))
            .GroupBy(r => (r.DailyChallengeId, r.UserId))
            .Select(g => g.OrderBy(r => r.First).ThenBy(r => r.Id).First())
            .GroupBy(r => r.DailyChallengeId)
            .ToDictionary(g => g.Key, g => g
                .OrderBy(r => new DayScore(r.Points, r.Correct, r.Wrong)).ThenBy(r => r.First)
                .Select(r => new Replay(r.Id, r.UserId, r.UserName!, r.Points, r.Correct, r.Wrong))
                .ToList());
    }

    /// <summary>
    /// De rijen van een dag- of specialklassement. Echte spelers zijn genummerd; nagespeelde rijen staan ertussen zonder eigen plaats
    /// (Rank = de plaats die ze zouden hebben, zoals <see cref="TrainingService.WouldBeRank"/>): wie toen 3de werd, blijft 3de.
    /// </summary>
    private async Task<List<LeaderboardEntry>> EntriesAsync(List<DayTotal> ranked, IEnumerable<Replay> replays, string userId)
    {
        var cards = await UserCardsAsync();
        var real = ranked.Select((t, i) => new LeaderboardEntry(
            i + 1, t.UserName, cards[t.UserId].AvatarId, cards[t.UserId].Level, t.Points, 1, t.Correct, 0, t.UserId == userId, t.Partial));
        var standings = ranked.Select(t => new DayStanding(t.UserId, t.Points, t.Correct, t.Wrong)).ToList();
        var replayed = replays.Select(r => new LeaderboardEntry(
            TrainingService.WouldBeRank(standings, r.Points, r.Correct, r.Wrong), r.UserName, cards[r.UserId].AvatarId, cards[r.UserId].Level,
            r.Points, 1, r.Correct, 0, r.UserId == userId, Replayed: true));
        // Een nagespeelde rij met plaats 4 komt vóór de echte 4de; bij gelijkstand gaat wie echt speelde voor (zie WouldBeRank).
        return real.Concat(replayed).OrderBy(e => e.Replayed ? e.Rank - .5 : e.Rank).ToList();
    }

    // ---------- Avatar en level ----------

    public record UserCard(string? AvatarId, int Level);

    /// <summary>Wat elke gebruiker gespeeld heeft (daily en online), als basis voor XP.</summary>
    public async Task<Dictionary<string, XpInput>> XpInputsAsync()
    {
        await SettleFinishedDaysAsync();
        var rows = await RowsAsync(a => true, c => true, includeSpecials: true); // ook specials en VAR-correcties leveren XP op
        var wins = await db.DailyChallenges
            .Where(c => c.WinnerUserId != null && c.SpecialEventId == null)
            .GroupBy(c => c.WinnerUserId!)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);
        var matchRows = await db.MatchPlayers
            .Where(p => p.Match.Status == MatchStatus.Finished)
            .Select(p => new
            {
                p.UserId, p.Rank,
                Stayers = p.Match.Players.Count(o => o.LeftAt == null),
                Firsts = p.Match.Players.Count(o => o.Rank == 1),
                Answers = p.Match.Questions.SelectMany(q => q.Answers).Where(a => a.UserId == p.UserId)
                    .Select(a => new { a.Correct, a.Points, Guessed = a.LastGuess != null }).ToList(),
            })
            .ToListAsync();
        // Een wedstrijd waarin je enkel paste of alles liet verlopen, levert geen XP op (Levels.Tried).
        var matches = matchRows.Where(p => p.Answers.Any(a => Levels.Tried(a.Correct, a.Points, a.Guessed)))
            .GroupBy(p => p.UserId)
            .Select(g => new { UserId = g.Key, Played = g.Count(), Won = g.Count(p => MatchRules.IsWin(p.Rank, p.Stayers, p.Firsts)) })
            .ToDictionary(x => x.UserId);

        var sizes = await ChallengeSizesAsync();
        var daily = rows.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.ToList());
        return daily.Keys.Union(matches.Keys).ToDictionary(id => id, id =>
        {
            var mine = daily.GetValueOrDefault(id) ?? [];
            var days = mine.GroupBy(r => r.ChallengeId).ToList();
            var online = matches.GetValueOrDefault(id);
            return new XpInput(
                // Een solo-type (De Zondag: 4 artikels, Detectivedag, de kaart: 2 delen) vult de hele dag: zijn vragen tellen samen
                // als een volle dag vragen (QuestionTypes.PlayedWeight). Juiste antwoorden, plus de deelpunten van types die zelden
                // helemaal juist zijn (QuestionRules.PartialScores: de solo-types, opstelling en counter); anders levert zo'n dag
                // amper XP op.
                // Overgeslagen vragen tellen niet als gespeeld (Levels.Tried). Een VAR-correctie levert enkel haar punten op.
                (int)Math.Round(mine.Where(Tried).Sum(r => QuestionTypes.PlayedWeight(r.Type))),
                mine.Where(r => r.Correction || r.Correct || QuestionRules.PartialScores(r.Type)).Sum(r => r.Points),
                days.Count(d => Levels.CompletedDay(d.Count(r => !r.Correction), d.Count(Tried), sizes.GetValueOrDefault(d.Key))),
                days.Count(d => d.Count(r => r.Correct) == sizes.GetValueOrDefault(d.Key)),
                wins.GetValueOrDefault(id),
                online?.Played ?? 0,
                online?.Won ?? 0);
        });
    }

    private static bool Tried(Row r) => !r.Correction && Levels.Tried(r.Correct, r.Points, r.Guessed);

    /// <summary>Hoeveel vragen elke reeks heeft (een opstellingsdag of mix heeft er minder dan 10).</summary>
    public Task<Dictionary<int, int>> ChallengeSizesAsync() =>
        db.DailyQuestions.GroupBy(q => q.DailyChallengeId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

    public async Task<LevelInfo> LevelOfAsync(string userId)
    {
        var inputs = await XpInputsAsync();
        return Levels.For(inputs.TryGetValue(userId, out var input) ? Levels.Xp(input) : 0);
    }

    /// <summary>
    /// Avatar en level van elke gebruiker, voor klassementen, statistieken en wedstrijden.
    /// Kort gecachet omdat een lopende wedstrijd dit bij elke actie opvraagt.
    /// </summary>
    public async Task<Dictionary<string, UserCard>> UserCardsAsync()
    {
        if (cache.TryGetValue("user-cards", out Dictionary<string, UserCard>? cached)) return cached!;

        var inputs = await XpInputsAsync();
        var users = await db.Users.Select(u => new { u.Id, u.AvatarId }).ToListAsync();
        var cards = users.ToDictionary(u => u.Id, u => new UserCard(
            u.AvatarId, Levels.For(inputs.TryGetValue(u.Id, out var i) ? Levels.Xp(i) : 0).Level));
        cache.Set("user-cards", cards, TimeSpan.FromSeconds(10));
        return cards;
    }

    /// <summary>Na een avatarwissel meteen de nieuwe tonen.</summary>
    public void ForgetUserCards() => cache.Remove("user-cards");

    // ---------- Podiums (voor het maandklassement) ----------

    public record Podium(int ChallengeId, bool IsSpecial, List<string> UserIds);

    /// <summary>
    /// Top 3 van elke afgelopen daily en special waarvan de datum in de periode valt,
    /// met dezelfde volgorde-regels als de dagwinnaar. Een VAR-correctie van na het afsluiten van de dag telt hier niet:
    /// zo blijft het podium dat van de dagwinnaar, en verliest niemand achteraf zijn bonus.
    /// </summary>
    public async Task<List<Podium>> PodiumsAsync(DateOnly from, DateOnly to)
    {
        await SettleFinishedDaysAsync();
        var settled = await db.DailyChallenges
            .Where(c => c.SettledAt != null && c.Date >= from && c.Date < to)
            .Select(c => new { c.Id, IsSpecial = c.SpecialEventId != null })
            .ToListAsync();
        var ids = settled.Select(c => c.Id).ToList();
        var totals = DayTotals(await RowsAsync(a => ids.Contains(a.DailyQuestion.DailyChallengeId),
                c => ids.Contains(c.DailyChallengeId) && c.CreatedAt < c.DailyChallenge.SettledAt, includeSpecials: true))
            .ToLookup(t => t.ChallengeId);

        return settled.Select(c => new Podium(c.Id, c.IsSpecial,
            RankDay(totals[c.Id]).Where(t => t.Points > 0).Take(MonthRules.PodiumBonus.Length).Select(t => t.UserId).ToList()))
            .ToList();
    }

    // ---------- Specials ----------

    /// <summary>Lopende, komende (30 dagen) en recente (30 dagen) specials, met jouw score.</summary>
    public async Task<List<SpecialSummary>> GetSpecialsAsync(string userId)
    {
        await SettleFinishedDaysAsync();
        var today = Today;
        var specials = await db.SpecialEvents
            .Where(s => s.StartDate <= today.AddDays(30) && s.EndDate >= today.AddDays(-30))
            .OrderBy(s => s.StartDate)
            .ToListAsync();
        var ids = specials.Select(s => s.Id).ToList();

        var challenges = await db.DailyChallenges
            .Where(c => c.SpecialEventId != null && ids.Contains(c.SpecialEventId.Value))
            .Select(c => new { SpecialId = c.SpecialEventId!.Value, Winner = c.Winner!.UserName })
            .ToDictionaryAsync(c => c.SpecialId, c => c.Winner);
        var mine = (await RowsAsync(a => a.UserId == userId && a.DailyQuestion.DailyChallenge.SpecialEventId != null, includeSpecials: true))
            .GroupBy(r => r.ChallengeId).ToList();
        var mineBySpecial = await db.DailyChallenges
            .Where(c => c.SpecialEventId != null && ids.Contains(c.SpecialEventId.Value))
            .Select(c => new { c.Id, SpecialId = c.SpecialEventId!.Value })
            .ToDictionaryAsync(c => c.SpecialId, c => c.Id);

        // Hoeveel vragen een reeks telt: de echte reeks als ze al bestaat, anders wat de mix van de special zou worden.
        var challengeIds = mineBySpecial.Values.ToList();
        var sizes = await db.DailyQuestions.Where(q => challengeIds.Contains(q.DailyChallengeId))
            .GroupBy(q => q.DailyChallengeId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        var disabled = (await db.DisabledQuestionTypes.Select(d => d.Type).ToListAsync()).ToHashSet();
        // Een geopende vraag telt als begonnen, ook als ze nog niet beantwoord is.
        var started = (await db.Attempts.Where(a => a.UserId == userId && challengeIds.Contains(a.DailyQuestion.DailyChallengeId))
            .Select(a => a.DailyQuestion.DailyChallengeId).Distinct().ToListAsync()).ToHashSet();

        return specials.Select(s =>
        {
            var hasChallenge = mineBySpecial.TryGetValue(s.Id, out var cid);
            var played = hasChallenge ? mine.FirstOrDefault(g => g.Key == cid)?.ToList() : null;
            var active = s.StartDate <= today && today <= s.EndDate;
            var count = hasChallenge && sizes.TryGetValue(cid, out var size)
                ? size
                : QuestionTypes.Mix(QuestionTypes.ResolveSpecial(s.Types, disabled)).Values.Sum();
            return new SpecialSummary(s.Id, s.Name, s.Icon, s.Description, s.StartDate, s.EndDate,
                active, s.StartDate > today,
                played?.Sum(r => r.Points), played?.Count ?? 0, challenges.GetValueOrDefault(s.Id), s.Theme,
                StartsToday: s.StartDate == today,
                DaysLeft: active ? s.EndDate.DayNumber - today.DayNumber : 0,
                QuestionCount: count,
                Started: hasChallenge && started.Contains(cid),
                StartsIn: s.StartDate > today ? s.StartDate.DayNumber - today.DayNumber : 0);
        }).ToList();
    }

    // ---------- Dagwinnaars ----------



    /// <summary>Legt de winnaar vast van elke dag die voorbij is en nog niet afgesloten werd.</summary>
    public async Task SettleFinishedDaysAsync()
    {
        var today = Today;
        // Een daily is voorbij na zijn dag, een special na zijn einddatum.
        var open = await db.DailyChallenges
            .Where(c => c.SettledAt == null
                        && ((c.SpecialEventId == null && c.Date < today) || (c.SpecialEventId != null && c.SpecialEvent!.EndDate < today)))
            .ToListAsync();
        if (open.Count == 0) return;

        var ids = open.Select(c => c.Id).ToList();
        // VAR-correcties van vóór het afsluiten tellen mee (zoals in PodiumsAsync); latere veranderen de winnaar niet meer.
        var totals = DayTotals(await RowsAsync(a => ids.Contains(a.DailyQuestion.DailyChallengeId),
                c => ids.Contains(c.DailyChallengeId), includeSpecials: true))
            .ToLookup(t => t.ChallengeId);

        foreach (var challenge in open)
        {
            var winner = RankDay(totals[challenge.Id]).FirstOrDefault();
            if (winner is { Points: > 0 })
            {
                challenge.WinnerUserId = winner.UserId;
                challenge.WinnerPoints = winner.Points;
            }
            challenge.SettledAt = clock.GetUtcNow().UtcDateTime;
        }
        await db.SaveChangesAsync();
    }

    public async Task<DayWinner?> GetLastWinnerAsync(string userId)
    {
        await SettleFinishedDaysAsync();
        var last = await db.DailyChallenges
            .Where(c => c.WinnerUserId != null && c.SpecialEventId == null)
            .OrderByDescending(c => c.Date)
            .Select(c => new { c.Date, c.Winner!.UserName, c.Winner.AvatarId, c.WinnerPoints, c.WinnerUserId })
            .FirstOrDefaultAsync();
        return last is null ? null : new DayWinner(last.Date, last.UserName!, last.AvatarId, last.WinnerPoints ?? 0, last.WinnerUserId == userId);
    }

    // ---------- Klassementen ----------

    public async Task<Leaderboard> GetDailyLeaderboardAsync(string userId)
    {
        var today = Today;
        var ranked = RankDay(DayTotals(await RowsAsync(a => a.DailyQuestion.DailyChallenge.Date == today, c => c.DailyChallenge.Date == today)));
        return new Leaderboard("Vandaag", $"Top 3 van de dag krijgt +{MonthRules.PodiumBonus[0]} / +{MonthRules.PodiumBonus[1]} / +{MonthRules.PodiumBonus[2]} in het maandklassement.",
            await EntriesAsync(ranked, [], userId));
    }

    /// <summary>
    /// Het dagklassement van een dag tot en met vandaag (backlog 059): vandaag zoals <see cref="GetDailyLeaderboardAsync"/>,
    /// een afgelopen dag zoals in de academie (wie naspeelde staat erbij, zonder plaats). Met de specials die die dag liepen.
    /// Een dag in de toekomst geeft null: daar valt niets te tonen, en zo lekt er niets.
    /// </summary>
    public async Task<DayBoard?> GetDayBoardAsync(string userId, DateOnly date)
    {
        var today = Today;
        if (date > today) return null;

        var dailies = db.DailyChallenges.Where(c => c.SpecialEventId == null);
        var first = await dailies.MinAsync(c => (DateOnly?)c.Date) ?? today;

        Leaderboard board;
        if (date == today)
            board = await GetDailyLeaderboardAsync(userId);
        else if (await dailies.Where(c => c.Date == date).Select(c => (int?)c.Id).FirstOrDefaultAsync() is { } id)
            board = await GetPastDayLeaderboardAsync(userId, id);
        else
            board = new Leaderboard("Klassement", null, []);

        // Enkel specials met een eigen reeks: zonder reeks is er geen klassement.
        var specials = await db.DailyChallenges
            .Where(c => c.SpecialEventId != null && c.SpecialEvent!.StartDate <= date && c.SpecialEvent.EndDate >= date)
            .OrderBy(c => c.SpecialEvent!.StartDate).ThenBy(c => c.SpecialEventId)
            .Select(c => new DaySpecial(c.SpecialEventId!.Value, c.SpecialEvent!.Name, c.SpecialEvent.Icon))
            .ToListAsync();

        return new DayBoard(date, first, board, specials.DistinctBy(s => s.Id).ToList());
    }

    /// <summary>
    /// Het klassement van één special, met dezelfde volgorde als de dagwinnaar. Na afloop staan wie haar in de academie naspeelde erbij.
    /// Zolang ze loopt niet, ook niet als een admin een afgelopen special verlengt: dan kan er al nagespeeld zijn.
    /// </summary>
    public async Task<Leaderboard> GetSpecialLeaderboardAsync(string userId, int specialId)
    {
        var ranked = RankDay(DayTotals(await RowsAsync(a => a.DailyQuestion.DailyChallenge.SpecialEventId == specialId, includeSpecials: true)));
        var challenge = await db.DailyChallenges.Where(c => c.SpecialEventId == specialId)
            .Select(c => new { c.Id, c.SpecialEvent!.EndDate }).FirstOrDefaultAsync();
        var replays = challenge is not null && TrainingRules.CanTrainSpecial(challenge.EndDate, Today)
            ? (await ReplaysAsync([challenge.Id])).GetValueOrDefault(challenge.Id) ?? []
            : [];
        return new Leaderboard("Klassement", $"Top 3 krijgt na afloop +{MonthRules.PodiumBonus[0]} / +{MonthRules.PodiumBonus[1]} / +{MonthRules.PodiumBonus[2]} in het maandklassement.",
            await EntriesAsync(ranked, replays, userId));
    }

    /// <summary>Het klassement van een voorbije daily (vanuit de academie), met wie haar naspeelde erbij.</summary>
    public async Task<Leaderboard> GetPastDayLeaderboardAsync(string userId, int challengeId)
    {
        var ranked = RankDay(DayTotals(await RowsAsync(a => a.DailyQuestion.DailyChallengeId == challengeId, c => c.DailyChallengeId == challengeId)));
        var replays = (await ReplaysAsync([challengeId])).GetValueOrDefault(challengeId) ?? [];
        return new Leaderboard("Klassement", "Nagespeelde scores staan erbij, maar tellen niet voor de dagwinnaar, het maandklassement of XP.",
            await EntriesAsync(ranked, replays, userId));
    }

    /// <summary>
    /// Je plaats in het klassement van vandaag (dezelfde volgorde als <see cref="GetDailyLeaderboardAsync"/>) en je plaats
    /// bij je vorige bezoek aan Home. Dit bezoek wordt meteen onthouden, zodat "▲ N plaatsen" maar één keer oplicht.
    /// Gebruik <see cref="QuizService.VisitDailyRankAsync"/>: die sluit eerst de verlopen vragen af.
    /// </summary>
    public async Task<DailyRank> VisitDailyRankAsync(string userId)
    {
        var today = Today;
        var ranked = RankDay(DayTotals(await RowsAsync(a => a.DailyQuestion.DailyChallenge.Date == today, c => c.DailyChallenge.Date == today)));
        var index = ranked.FindIndex(t => t.UserId == userId);
        int? rank = index < 0 ? null : index + 1;

        var seen = await db.Users.Where(u => u.Id == userId)
            .Select(u => new { u.HomeRank, u.HomeRankDate })
            .SingleAsync();
        var previous = seen.HomeRankDate == today ? seen.HomeRank : null;

        // Rechtstreeks bijwerken: geen botsing met de ConcurrencyStamp van Identity als er tegelijk iets anders aan de gebruiker wijzigt.
        if (seen.HomeRankDate != today || seen.HomeRank != rank)
            await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(set => set
                .SetProperty(u => u.HomeRank, rank)
                .SetProperty(u => u.HomeRankDate, today));

        // Je reeks voor het Stats-tegeltje op Home: enkel je speeldagen, niet de hele statistiek.
        var myDates = await db.Attempts
            .Where(a => a.UserId == userId && a.AnsweredAt != null && a.DailyQuestion.DailyChallenge.SpecialEventId == null)
            .Select(a => a.DailyQuestion.DailyChallenge.Date)
            .Distinct()
            .ToListAsync();

        return new DailyRank(today, rank, ranked.Count, previous, Streaks(myDates, today).Current);
    }

    // ---------- Statistieken ----------

    public async Task<StatsOverview> GetStatsAsync(string userId)
    {
        await SettleFinishedDaysAsync();
        var today = Today;

        var rows = await RowsAsync(a => true);
        var days = DayTotals(rows).ToList();
        var names = rows.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.First().UserName);
        var winners = await db.DailyChallenges
            .Where(c => c.WinnerUserId != null && c.SpecialEventId == null)
            .Select(c => new { c.Id, c.Date, UserId = c.WinnerUserId! })
            .ToListAsync();

        var users = await UserCardsAsync();
        var cards = new List<StatCard>();
        void Add(string icon, string title, string caption, string? user, string value)
        {
            if (user is not null) cards.Add(new StatCard(icon, title, caption, names[user], users[user].AvatarId, value, user == userId));
        }

        // Meeste dagzeges
        var winCounts = winners.GroupBy(w => w.UserId).Select(g => (User: g.Key, Count: g.Count()))
            .OrderByDescending(x => x.Count).ToList();
        if (winCounts.Count > 0)
            Add("crown", "Meeste dagzeges", "Vaakst de beste van de dag", winCounts[0].User, $"{winCounts[0].Count}×");

        // Hoogste dagscore
        var bestDay = days.OrderByDescending(d => d.Points).ThenBy(d => d.FinishedAt).FirstOrDefault();
        if (bestDay is { Points: > 0 })
            Add("flame", "Hoogste dagscore", $"Op {DutchDates.DayMonth(bestDay.Date)}", bestDay.UserId, $"{bestDay.Points}");

        // Eeuwige tweede
        var settledIds = winners.Select(w => w.Id).ToHashSet();
        var seconds = days.Where(d => settledIds.Contains(d.ChallengeId))
            .GroupBy(d => d.ChallengeId)
            .Select(g => RankDay(g).Skip(1).FirstOrDefault())
            .Where(d => d is not null)
            .GroupBy(d => d!.UserId).Select(g => (User: g.Key, Count: g.Count()))
            .OrderByDescending(x => x.Count).FirstOrDefault();
        if (seconds.User is not null)
            Add("number-circle-two", "Eeuwige tweede", "Vaakst net naast de dagzege", seconds.User, $"{seconds.Count}×");

        // Snelste vinger: juist bij de eerste tip zonder foute poging
        var fastest = rows.Where(r => r.Points == 100 && !QuestionTypes.Get(r.Type).Alone).GroupBy(r => r.UserId)
            .Select(g => (User: g.Key, Count: g.Count())).OrderByDescending(x => x.Count).FirstOrDefault();
        if (fastest.User is not null)
            Add("lightning", "Snelste vinger", "Meeste antwoorden bij de eerste tip", fastest.User, $"{fastest.Count}×");

        // Perfecte dagen: 10 op 10
        var sizes = await ChallengeSizesAsync();
        var perfect = days.Where(d => d.Correct == sizes.GetValueOrDefault(d.ChallengeId)).GroupBy(d => d.UserId)
            .Select(g => (User: g.Key, Count: g.Count())).OrderByDescending(x => x.Count).FirstOrDefault();
        if (perfect.User is not null)
            Add("seal-check", "Perfecte dagen", "Alle vragen van de dag juist", perfect.User, $"{perfect.Count}×");

        // Scherpschutter: hoogste raakpercentage
        var sharp = rows.GroupBy(r => r.UserId).Where(g => g.Count() >= 20)
            .Select(g => (User: g.Key, Pct: Percent(g.Count(r => r.Correct), g.Count())))
            .OrderByDescending(x => x.Pct).FirstOrDefault();
        if (sharp.User is not null)
            Add("target", "Scherpschutter", "Hoogste % juist (min. 20 vragen)", sharp.User, $"{sharp.Pct}%");

        // Hoogste gemiddelde dagscore
        var average = days.GroupBy(d => d.UserId).Where(g => g.Count() >= 3)
            .Select(g => (User: g.Key, Avg: (int)Math.Round(g.Average(d => d.Points))))
            .OrderByDescending(x => x.Avg).FirstOrDefault();
        if (average.User is not null)
            Add("chart-line-up", "Constantste speler", "Hoogste gemiddelde per dag (min. 3 dagen)", average.User, $"{average.Avg}");

        // Snelste gemiddelde reactietijd
        var quick = rows.Where(r => r.Correct).GroupBy(r => r.UserId).Where(g => g.Count() >= 10)
            .Select(g => (User: g.Key, Sec: g.Average(r => (r.AnsweredAt - r.StartedAt).TotalSeconds)))
            .OrderBy(x => x.Sec).FirstOrDefault();
        if (quick.User is not null)
            Add("timer", "Bliksemsnel", "Snelste gemiddelde tijd per juist antwoord", quick.User, $"{quick.Sec:0.0} s");

        // Langste reeks
        var streak = days.GroupBy(d => d.UserId)
            .Select(g => (User: g.Key, Streak: Streaks(g.Select(d => d.Date), today).Longest))
            .OrderByDescending(x => x.Streak).FirstOrDefault();
        if (streak is { User: not null, Streak: >= 2 })
            Add("calendar-check", "Trouwste speler", "Langste reeks dagen na elkaar gespeeld", streak.User, $"{streak.Streak} dagen");

        // Gokker van dienst
        var gambler = rows.GroupBy(r => r.UserId)
            .Select(g => (User: g.Key, Wrong: g.Sum(r => r.WrongGuesses)))
            .OrderByDescending(x => x.Wrong).FirstOrDefault();
        if (gambler is { User: not null, Wrong: > 0 })
            Add("dice-five", "Gokker van dienst", "Meeste foute pogingen", gambler.User, $"{gambler.Wrong}");

        return new StatsOverview(MyStatsFor(userId, rows, days, winners.Count(w => w.UserId == userId), today),
            cards, Hardest(rows, today)); // maandwinnaars: zie GoldenBallService
    }

    private static MyStats MyStatsFor(string userId, List<Row> rows, List<DayTotal> days, int wins, DateOnly today)
    {
        var mine = rows.Where(r => r.UserId == userId).ToList();
        var myDays = days.Where(d => d.UserId == userId).ToList();
        var (current, longest) = Streaks(myDays.Select(d => d.Date), today);
        return new MyStats(
            myDays.Count,
            wins,
            myDays.Count == 0 ? 0 : myDays.Max(d => d.Points),
            myDays.Count == 0 ? 0 : (int)Math.Round(myDays.Average(d => d.Points)),
            Percent(mine.Count(r => r.Correct), mine.Count),
            mine.Count(r => r.Points == 100 && !QuestionTypes.Get(r.Type).Alone),
            current,
            longest);
    }

    /// <summary>Spelers die het minst geraden werden. Enkel afgelopen dagen, zodat niets van vandaag verklapt wordt.</summary>
    private static List<HardQuestion> Hardest(List<Row> rows, DateOnly today) =>
        rows.Where(r => r.Date < today && r.PlayerName != null)
            .GroupBy(r => r.PlayerName!)
            .Where(g => g.Count() >= 2)
            .Select(g => new HardQuestion(g.Key, Percent(g.Count(r => r.Correct), g.Count()), g.Count()))
            .OrderBy(h => h.CorrectPercent).ThenByDescending(h => h.Attempts)
            .Take(5)
            .ToList();

    private static int Percent(int part, int total) => total == 0 ? 0 : (int)Math.Round(100.0 * part / total);

    /// <summary>Huidige reeks (tot vandaag of gisteren) en langste reeks opeenvolgende speeldagen.</summary>
    internal static (int Current, int Longest) Streaks(IEnumerable<DateOnly> dates, DateOnly today)
    {
        var sorted = dates.Distinct().Order().ToList();
        int longest = 0, run = 0;
        for (var i = 0; i < sorted.Count; i++)
        {
            run = i > 0 && sorted[i - 1].AddDays(1) == sorted[i] ? run + 1 : 1;
            longest = Math.Max(longest, run);
        }
        var current = sorted.Count > 0 && sorted[^1] >= today.AddDays(-1) ? run : 0;
        return (current, longest);
    }
}
