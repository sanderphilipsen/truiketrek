# 061 – Prijzenkast: de ballen als bekers, specials als vaantje

- **Soort:** ux
- **Status:** gedaan
- **Prioriteit:** midden
- **Moeite:** S–M
- **Aangemaakt:** 2026-11-04
- **Bron:** verbeterpunten van de eigenaar (2026-11-04)

## Waarom

In de prijzenkast staat de maandwinst nu als **beker** met *"Maand · Oktober 2026 · 812 pnt"*, en de 2e en 3e van de maand krijgen een zilveren/bronzen medaille-icoon. Dat klopt niet met hoe de maand beleefd wordt: de nummer 1 wint de **Gouden Bal**. Die bal is de beker; hij hoort er ook zo uit te zien. Specials staan nu tussen de bekers, maar horen daar niet: bekers blijven exclusief voor het maandpodium.

## Wat

### Rubriek "Bekers" = de ballen van het maandpodium

- 1e van de maand: **gouden bal**, 2e: **zilveren bal**, 3e: **bronzen bal** (zelfde bal-icoon, drie kleuren).
- Onder de bal enkel **oktober 2026**. Geen woord "Maand", geen punten.
- De rubriek blijft **Bekers** heten en staat **prominent**: bovenaan de prijzenkast, met grote ballen (groter dan de badges en vaantjes). De gouden bal springt er het meest uit.
- Alleen het maandpodium komt hier. Een special-zege is **geen** beker (beslist 2026-11-04).

### Rubriek "Vaantjes" = gewonnen specials

- Wie een special wint, krijgt een **vaantje** met de naam en het icoon van de special (bv. 🎃 Halloween Special) en de datum eronder. Geen punten.
- Eigen rubriek **Vaantjes**, onder de bekers en kleiner.

### Teksten mee aanpassen

- Legende onder het maandklassement (*"Top 3: beker, de eerste de Gouden Bal"*): bv. *"Top 3: gouden, zilveren of bronzen bal."*
- Lege toestand bij de bekers (*"Eindig in de top 3 van een maand of win een special!"*): enkel nog de top 3 van een maand. Lege toestand bij de vaantjes: *"Win een special."*
- Telling bovenaan de prijzenkast (*"x bekers"*) telt geen specials meer mee; FAQ en badges die bekers tellen nakijken.

## Beslist

- 2026-11-04: special-zege is geen beker, maar een **vaantje** in een eigen rubriek.
- 2026-11-04: de gouden, zilveren en bronzen bal **zijn** de bekers en staan prominent onder "Bekers".

## Open vragen

1. **Badges** die bekers tellen: tellen die voortaan enkel ballen (maandpodium)? Krijgen specials een eigen badge voor vaantjes?
2. **Profiel en Home:** de Gouden Bal-strook en de ster op het shirt blijven zoals ze zijn. Tonen we op het spelersprofiel ook de zilveren/bronzen ballen? (Het profiel gebruikt dezelfde component `BadgesAndTrophies`, dus standaard: ja.)

## Aanpak (optioneel)

- **Shared:** `Trophy` met `TrophyKind.Month` wordt als bal getoond (goud/zilver/brons via `Place`). `TrophyKind.Special` wordt een vaantje; de DTO krijgt het icoon en de datum van de special mee (`ProgressService.TrophiesAsync`).
- **Client:** `BadgesAndTrophies.razor` krijgt drie rubrieken: Bekers (ballen, groot), Vaantjes, Badges. Bal-icoon in goud/zilver/brons en een wimpelvorm voor het vaantje (`ux-designer`).
- Geen datamodelwijziging nodig: de podia worden al berekend uit het maandklassement, de special-zeges uit `DailyChallenges`.

## Notities

- 2026-11-04: gebouwd. Bekers = grote gouden/zilveren/bronzen bal met enkel de maand eronder; vaantjes (wimpel met het icoon van de special en de laatste dag) in een eigen rubriek. Tellingen "x bekers" op de prijzenkast en de spelersfiche tellen enkel de ballen. Badges ongewijzigd: ze telden al enkel het maandpodium.
