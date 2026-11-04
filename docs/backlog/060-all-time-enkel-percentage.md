# 060 – All-time: onder de naam enkel het percentage

- **Soort:** ux
- **Status:** gedaan
- **Prioriteit:** midden
- **Moeite:** S
- **Aangemaakt:** 2026-11-04
- **Bron:** verbeterpunten van de eigenaar (2026-11-04)

## Waarom

Onder elke naam in het all-time klassement staat nu bv. *"412 vragen · 78% · 1 beker · 1 Gouden Bal"*. Dat is te druk; het percentage is het interessante getal. Het aantal vragen en de prijzen horen in de prijzenkast en op het profiel.

## Wat

- Onder de naam enkel het gemiddelde: **78%**.
- Weg: aantal gespeelde vragen, bekers en Gouden Ballen.
- Blijft: de melding *"Nog niet gerangschikt: x/y vragen"* voor wie zelf nog niet genoeg speelde (anders weet je niet waarom je ontbreekt).

## Aanpak

- `AllTimeLabel` in `Klassement.razor` terugbrengen tot `$"{e.Average}%"`.
- Velden in `AllTimeEntry` die de client dan niet meer gebruikt (`Questions`, `Trophies`, `GoldenBalls`) mogen weg uit de DTO en de query, als niets anders ze nodig heeft.

## Notities

- 2026-11-04: gebouwd. De velden in `AllTimeEntry` zijn (nog) niet verwijderd: tests en de server gebruiken ze nog.
