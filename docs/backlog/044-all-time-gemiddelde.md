# 044 – All-time: gemiddelde met een bonus voor volume

- **Soort:** feature
- **Status:** gedaan (commit "All-time: gemiddelde met een bonus voor volume")
- **Prioriteit:** midden
- **Moeite:** M
- **Aangemaakt:** 2026-10-31
- **Bron:** eigen idee (herwerkt [041](041-all-time-klassement.md))

## Waarom

All-time is nu de som van de maandtotalen ([041](041-all-time-klassement.md)). Daardoor wint wie het meest speelt, ook met een matig gemiddelde. Een sterke speler die minder vaak speelt, kan zo nooit bovenaan komen. Veel spelen moet blijven helpen, maar het gemiddelde moet ook meetellen.

## Wat

### Wie staat erin

- Je staat in het klassement vanaf **60 beantwoorde vragen** (daily + specials + online samen), `MonthRules.AllTimeMinQuestions`.
- Wie eronder zit, ziet onderaan het eigen aantal: "Nog niet gerangschikt: 42/60 vragen".
- Er wordt geteld vanaf oktober 2026 (`AllTimeFrom` blijft).

### De berekening

1. **Score per vraag in procent:** `punten / maximum van die vraag`. Met ruwe punten zou een Lijst (1000) zwaarder wegen dan een gewone vraag (100).
2. **Kwaliteit met een correctie voor weinig vragen.** Wie weinig vragen speelde, wordt naar het gemiddelde van iedereen (C) getrokken:
   `kwaliteit = (som van de %'en + 60 × C) / (aantal vragen + 60)`
3. **Volume, met een afnemend effect:** `volume = 1 + 0,12 × log2(vragen / 60)`. Twee keer zoveel vragen geeft dus +12%. In het eerste voorstel was dat +10%.
4. **Eindscore** = `kwaliteit × volume × 1000`, afgerond.

De drie getallen (60, 60 en 0,12) staan als regels in Shared, zodat we ze later kunnen bijstellen.

Voorbeeld met C = 50%:

| Speler | Vragen | Gemiddelde | Kwaliteit | Volume | Score |
|---|---|---|---|---|---|
| Veelspeler | 900 | 50% | 50,0% | ×1,47 | 734 |
| Trouwe speler | 600 | 60% | 59,1% | ×1,40 | 826 |
| Sterk, minder vaak | 200 | 80% | 73,1% | ×1,21 | 883 |
| Topper | 160 | 95% | 82,7% | ×1,17 | 968 |
| Topper, net boven het minimum | 70 | 95% | 74,2% | ×1,03 | 762 |

### Online

- Elke beantwoorde vraag uit een afgelopen online wedstrijd telt mee, voor het minimum en voor het gemiddelde.
- Als percentage telt enkel de **basisscore** van de vraag (`MatchAnswer.Points / maximum`). De positiebonus (50/30/15) telt niet mee, want die hangt af van je tegenstanders en niet van je kennis.
- Een online vraag weegt **half** in het gemiddelde. Je speelt online niet onder dezelfde omstandigheden als de daily: je kiest zelf de types, je kan tegen een vriend spelen en vragen kunnen terugkomen.
- Er telt **maximaal 30 online vragen per dag**, zodat niemand volume kan "farmen" met eindeloze partijtjes.
- Een wedstrijd telt enkel als er minstens 2 spelers tot het einde bleven (`MatchRules.StayersForWin`), zoals bij zeges.
- **Derby:** wapens (rode kaart, stelen, dubbel-of-niks) vervormen de score. Zo'n vraag telt mee voor het minimum, maar niet voor het gemiddelde.

### Wat valt weg

- De **podiumbonussen** (dag en maand) tellen niet meer mee in all-time. In het gemiddelde passen ze niet, en ze belonen vooral veelspelers. In het maandklassement blijven ze gewoon.

### De stand beweegt elke dag

- All-time telt **tot en met vandaag**, dus ook de lopende maand. De regel "verandert enkel op de 1e" uit 041 vervalt.
- **Pijltjes** zoals in de Maand-tab: je huidige plaats tegenover de stand aan het begin van vandaag (Belgische tijd). Een speler die vandaag voor het eerst over 60 vragen gaat, krijgt een "nieuw"-label in plaats van een pijltje.
- Onder de naam blijft hetzelfde staan als nu: "2 maanden · 1 beker · 1 Gouden Bal". Daaraan verandert niets. Rechts staat de score in plaats van het puntentotaal, met daaronder in het klein het gemiddelde en het aantal vragen ("78% · 412 vragen").

### Nieuw op de spelerspagina: dagen op nummer 1

- Een extra stat: **"Dagen op 1 in all-time"**.
- Een dag telt voor wie aan het einde van die dag (middernacht, Belgische tijd) eerste stond in all-time.
- De stand van vroegere dagen ligt vast. Er komt dus een kleine tabel `AllTimeLeaders` (datum, user-id), die bij de dagwissel gevuld wordt met de nummer 1 van gisteren. Eenmalig worden alle dagen vanaf oktober opnieuw berekend. Hiervoor is een migratie nodig.

## Open vragen

Geen meer, zie de beslissingen hieronder.

## Zoals gebouwd

- **Wat telt bij daily en specials:** van een afgesloten daily of special telt elke vraag zodra je er één van begon. Wat je liet liggen, telt als 0, zodat je moeilijke vragen niet kan overslaan om je gemiddelde te sparen. Van een lopende daily of special telt elke vraag die je begon (nog niet beantwoord = 0). Een solo-type telt zoals bij de XP (`QuestionTypes.PlayedWeight`): een Lijst-dag of kaartdag is 10 vragen.
- **Derby** telt enkel voor het minimum, niet voor de volumebonus. Anders kan je volume opbouwen door elke dag een derby te laten liggen (gevonden door spelregel-reviewer).
- **Online:** een wedstrijd telt als ze gespeeld is met minstens 2 spelers (`MatchRules.MinSeats`). Dat geldt ook als ze stopte omdat iedereen vertrok, want anders laat je een slechte wedstrijd verdwijnen door samen te vertrekken. Dat is iets anders dan "2 spelers tot het einde", want anders kan je je slechte wedstrijd laten wegvallen door te vertrekken. Elke afgelopen vraag telt voor iedereen die meedeed: niet beantwoord of vertrokken telt als 0.
- **Onder de naam:** "412 vragen · 78% · 1 beker · 1 Gouden Bal". Het aantal maanden is vervangen door het aantal vragen en het gemiddelde. Bekers en Gouden Ballen komen zoals voorheen uit de afgesloten maanden.
- **Dagen op 1:** wordt lui vastgelegd (`AllTimeService.SettleAsync`, zoals de Gouden Bal), bij het eerste spelersprofiel dat het nodig heeft. De eerste keer worden alle dagen vanaf 1 oktober 2026 berekend. Tabellen `AllTimeLeaders` en `AllTimeDays`, migratie `AllTimeLeaders`.
- **Code:** `AllTimeService` (nieuw, vervangt `MonthRankingService.GetAllTimeAsync`), regels in `MonthRules`, tests in `AllTimeTests`.

## Aanpak

- Shared (`MonthRules`): `AllTimeMinQuestions`, `AllTimePriorWeight`, `AllTimeVolumeWeight`, `AllTimeOnlineWeight`, `AllTimeOnlinePerDay`, een pure functie `AllTimeScore(...)` en een nieuwe uitleg. `AllTimeEntry` krijgt `Score`, `Average`, `Questions` en `PreviousRank`. `AllTimeRanking` krijgt het eigen aantal vragen als je nog niet gerangschikt bent. De maximumpunten per vraag komen uit `QuestionTypes`.
- Server: `MonthRankingService.GetAllTimeAsync` rekent per vraag in plaats van per maand en geeft ook de stand van gisteren terug (voor de pijltjes). De bekers en Gouden Ballen blijven uit de maandstanden komen. Er komt een tabel `AllTimeLeaders` met een migratie, een vulling bij de dagwissel en een eenmalige backfill. Op de spelerspagina komt de stat "dagen op 1". Een `IMemoryCache` per dag voor de stand van gisteren.
- Client: de tab All-time in `Klassement.razor` (pijltjes, score, gemiddelde, "nog niet gerangschikt"), de spelerspagina en de FAQ.
- Tests: de formule (minimum, correctie, volume), online (half gewicht, plafond per dag, derby, wedstrijd met één blijver), de pijltjes tegenover gisteren, de dagen op 1 met gelijke stand, en de lopende maand die meetelt.
- Daarna laten nakijken door spel-econoom (de getallen) en spelregel-reviewer.

## Notities

- 2026-10-31: beslist met de gebruiker: online telt mee, minimum 60 vragen, volume iets zwaarder dan het eerste voorstel (0,10), de stand beweegt elke dag met pijltjes tegenover 1 dag, bekers en Gouden Ballen blijven onder de naam, en er komt een stat "dagen op nummer 1" op de spelerspagina.
- 2026-10-31: online zoals voorgesteld (basisscore, half gewicht, max. 30 per dag, derby enkel voor het aantal). Een gedeelde eerste plaats telt voor allebei als "dag op 1". De Academie telt niet mee. Volume blijft 0,12.
