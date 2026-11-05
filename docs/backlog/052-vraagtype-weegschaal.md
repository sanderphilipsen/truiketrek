# 052 – Vraagtype "De Weegschaal": welke kant weegt zwaarder?

- **Soort:** feature
- **Status:** gedaan (gebouwd 2026-11-04, gecommit 2026-11-05 samen met Eindstand; inhoud: alle 9 maatstaven goedgekeurd op 2026-11-05)
- **Prioriteit:** midden
- **Moeite:** S–M (bouw S, inhoud S dankzij bestaande data)
- **Aangemaakt:** 2026-11-04
- **Bron:** out-of-the-box-brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

[Hoger of lager](026-vraagtype-hoger-of-lager.md) vergelijkt twee getallen. De Weegschaal vergelijkt **groepen**: drie spelers links, drie rechts. Je moet optellen en inschatten, en één uitschieter kan alles kantelen. Dat geeft verrassingen ("die drie samen hebben mínder dan hij alleen?"). Het is één tik, snel, en het kantelen van de weegschaal is een mooi moment.

## Wat

- Je ziet een weegschaal met links 3 spelers en rechts 3 spelers (of 1 tegen 3), en een maatstaf: **interlands**, **interlandgoals**, **competitiegoals**, **transfersom**, **gewonnen titels**, ...
- Je tikt op de kant die zwaarder weegt.
- De weegschaal kantelt, en per speler verschijnt zijn getal, met de totalen onderaan.

### Voorbeeld van de vorm

> **⚖️ Wie heeft samen de meeste interlands voor België?**
> Links: speler A · speler B · speler C
> Rechts: speler D · speler E · speler F
>
> *(Alleen om de vorm te tonen. De echte getallen komen met bronnen en een peildatum.)*

### Voorstel spelregels

- **100 punten** per vraag, mixbaar, ook online. Korte tijd (15 seconden), 100 → 50 (sneller = meer). Fout = 0.
- Omdat het een keuze uit twee is, telt een reeks van **3 weegschalen** als één vraag (elk ±33 punten), zodat gokken niet loont.
- **Spanning:** de server kiest groepen waarvan de totalen dicht bij elkaar liggen (bv. maximaal 15% verschil), en liefst met één verrassing (een groep met één uitschieter tegen een groep van middenmoters).
- **Gelijk** kan niet voorkomen: de server kiest nooit twee gelijke totalen.
- Server-autoriteit zoals altijd: de client krijgt namen en maatstaf, nooit de getallen vóór het antwoord.

## Open vragen

1. **Welke maatstaven eerst?** Voorstel: interlands en interlandgoals voor België, omdat die data het makkelijkst te controleren is.
2. **Vast 3 tegen 3, of ook 1 tegen 3 en 2 tegen 4?** Ongelijke groepen geven meer verrassing.
3. **Vaste sets of door de server samengesteld?** Samenstellen uit de spelersdatabase geeft eindeloos veel vragen, maar dan moeten de getallen per speler in de data staan.
4. **Tijdgevoelig:** interlands en goals van actieve spelers veranderen. Met `asOf` werken zodat `inhoud-onderhoud` ze bijwerkt, en de peildatum tonen bij de vraag?
5. **Transfersommen** zijn vaak onzeker (bedragen "naar verluidt"). Weglaten, of alleen met betrouwbare bronnen?

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Weegschaal`, regels in `QuestionRules` (aantal weegschalen per vraag, max. verschil), een DTO met twee groepen en de maatstaf.
- **Server:** getallen per speler (veld in `Data/players/*.json` of een aparte tabel `weegschaal.json` per maatstaf, met bron en `asOf`). Een samensteller die groepen kiest met totalen dicht bij elkaar en nooit gelijk.
- **Client:** weegschaal met twee schalen, kantelanimatie met lichte "doorschommeling", getallen die optellen (`animatie-bouwer`), respect voor "minder beweging".
- **Inhoud:** `speler-redacteur` of `inhoud-onderhoud` vult de getallen aan met bronnen.
- **Tests:** totalen nooit gelijk, verschil binnen de grens, geen getallen in de DTO, daglimiet.

## Notities

**2026-11-04: gebouwd.** De keuzes van de eigenaar op de open vragen:
1. Maatstaven: een open lijst (interlands, goals, transfersom, wedstrijden voor een club, ...), elk met een eigen vraag en eenheid in `weegschaal.json`.
2. Vormen: een mix van 3-3 (meest), 1-3 en 2-4.
3. De server stelt de weegschalen zelf samen uit de spelers van een maatstaf.
4. Tijdgevoelig: `asOf` per maatstaf, getoond als "Stand op ..." bij de vraag.
5. Transfersommen: meenemen, maar enkel met een harde bron.

Spelregels zoals gebouwd: 3 weegschalen per vraag, 12 s per weegschaal (100 → 50 % van 34/33/33), een pauze van 2,5 s na elke tik die niet meetelt. De zwaarste kant weegt minstens 25 meer (vraag van de eigenaar), en hoogstens 15 % of 50 bij kleine totalen. Een gespeelde vraag bewaart haar namen en getallen. Enkel goedgekeurde maatstaven; een maatstaf draagt hoogstens 2 vragen per reeks.

**Inhoud (controle door inhoud-controleur, 2026-11-04):**
- Goedgekeurd: interlands België, interlandgoals België.
- Goedgekeurd na correctie: Champions League-goals. De actieve spelers (Lewandowski, Mbappé, Haaland, Kane, Salah) zijn weggelaten, er blijven er 15. De peildatum is die van de bron (2026-11-03), omdat Neymar, Müller en Cavani nog actief zijn.
- Niet goedgekeurd: transfergeld (omgerekende ponden, maar 8 harde bedragen), Club Brugge 2×, Anderlecht 2× en Standard. De clublijsten steunen op één Wikipedia-lijst uit 2017; bij Standard moet "Christian Pilot" "Christian Piot" zijn, en "officiële" wedstrijden zijn eigenlijk competitiewedstrijden.
- Een dag met enkel De Weegschaal vraagt minstens 5 goedgekeurde maatstaven (nu 3). Tot dan gaat het type enkel in een mix. Premier League-goals van Belgen ontbreken nog (geen volledige bron gevonden).

**2026-11-05: overige zes maatstaven goedgekeurd door de eigenaar,** ondanks het advies van de controleur. De gekende fouten zijn wel verbeterd: "Christian Pilot" is Christian Piot; Franky Van der Elst heeft 619 wedstrijden voor Club Brugge (was 622, Voetbalkrant 2026); de Standard-vraag gaat nu over competitiewedstrijden, met Onyewu 140 en Runje 168 (was hun totaal). Blijvend risico: de clublijsten (Club Brugge, Anderlecht, Standard) steunen op één Wikipedia-lijst zonder bronnen per rij, en de transfersommen zijn deels omgerekende ponden. Bij twijfel of een melding: eerst hier kijken. Met 9 maatstaven kan De Weegschaal nu ook een dag alleen vullen.
