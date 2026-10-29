# 041 – All-time klassement

- **Soort:** feature
- **Status:** gedaan (commit "All-time klassement als vierde tab")
- **Prioriteit:** midden
- **Moeite:** M
- **Aangemaakt:** 2026-10-29
- **Bron:** eigen idee

## Waarom

Na de eerste volledige maand willen we kunnen terugkijken: wie heeft over alle maanden heen het meest gepresteerd? Dag en maand blijven de klassementen waar het om draait (dagzege, beker, Gouden Bal). All-time is een eregalerij, geen derde strijd.

Dit herziet de beslissing van 2026-10-22 in [002](002-herwerking-klassementen.md) ("geen week, seizoen, all-time") en de regel "drie tabs, meer komt er niet bij".

## Wat

### Plaats: een vierde tab achteraan

Vandaag, Maand, Online, **All-time**. All-time staat achteraan, want dag en maand blijven de klassementen waar het om draait.

- Adres: `/klassement?tab=alltime`.
- Je ziet geen zones en geen pijltjes, enkel de medailles voor de top 3.
- Onder de naam staat bv. "2 maanden · 1 beker · 1 Gouden Bal". Een beker is een top 3 in een maand, een Gouden Bal een eerste plaats.

### Wat telt: de som van de afgesloten maanden

- **All-time = de som van de eindtotalen van alle afgesloten maanden vanaf oktober 2026** (daily + specials + podiumbonussen, met dezelfde telling als `MonthRankingService.ComputeAsync`). September 2026 telt niet mee, want toen gold nog de oude telling met online punten.
- **De lopende maand telt niet mee.** All-time verandert dus maar één keer per maand, op de 1e. Daardoor blijft de maand de strijd van elke dag.
- Er wordt niets opgeslagen: de stand wordt per afgesloten maand berekend. Er is nog geen cache, want met een handvol maanden is dat niet nodig. Wordt het traag, dan kan het in `IMemoryCache` tot de volgende maandwissel, want de stand ligt toch vast.

### Vanaf wanneer zichtbaar

- Regels in Shared: `MonthRules.AllTimeFrom` (oktober 2026, de eerste maand die telt), `AllTimeOpen` (vanaf 1 november 2026) en `AllTimeMonths`. Vóór 1 november staat de tab er niet en geeft het endpoint een lege lijst.
- Endpoint: `GET /api/leaderboard/alltime`, met rijen `AllTimeEntry` (totaal, `Months`, `Trophies`, `GoldenBalls`).

## Beslissingen

- 2026-10-29: de voorstellen goedgekeurd: tellen vanaf oktober 2026, een som en geen beloning. Wel een **vierde tab** in plaats van een schakelaar in de Maand-tab.

## Aanpak

- Shared: `MonthRules.AllTimeFrom` / `AllTimeOpen` / `AllTimeMonths` / `AllTimeExplanation`, DTO's `AllTimeRanking` / `AllTimeEntry`.
- Server: `MonthRankingService.GetAllTimeAsync`, met een endpoint in `QuizEndpoints`.
- Client: een vierde tab in `Klassement.razor` die `LeaderboardList` hergebruikt, iets krappere tabs (`.board-tabs`), `ApiClient`.
- Tests in `MonthRankingTests`: de regels, leeg tijdens de eerste maand, de optelling over maanden (de lopende maand telt niet), bekers en Gouden Ballen, september telt niet mee.
- Geen migratie nodig.
