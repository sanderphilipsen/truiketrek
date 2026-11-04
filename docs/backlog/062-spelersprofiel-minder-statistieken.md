# 062 – Spelersprofiel: drie statistieken, maar groter

- **Soort:** ux
- **Status:** gedaan
- **Prioriteit:** midden
- **Moeite:** S
- **Aangemaakt:** 2026-11-04
- **Bron:** verbeterpunten van de eigenaar (2026-11-04)

## Waarom

Op het profiel van een speler staan nu vijf kleine cijfers naast elkaar: dagen gespeeld, dagzeges, beste dag, online rating en dagen 1e all-time. Dat is te veel en niets springt eruit. Drie cijfers vertellen het verhaal van een speler; die mogen prominent.

## Wat

- **Houden, en groter tonen:** dagen gespeeld, dagzeges, dagen 1e all-time.
- **Weg:** beste dag en online rating.
- Drie brede tegels met een groot cijfer en een label eronder, net onder de kop met avatar en level.

## Open vragen

1. **Ook op je eigen profiel** (`Profiel.razor`) dezelfde drie, of gaat het enkel om het profiel van een andere speler?
2. **Online rating** verdwijnt van het profiel: is die nog ergens anders zichtbaar (Online-klassement)? Voorstel: ja, dat volstaat.
3. Mag een tegel een klein icoon krijgen (kalender, kroon, ster) om ze herkenbaarder te maken?

## Aanpak (optioneel)

- `Speler.razor`: `my-stats five` → een nieuwe variant met drie grote tegels (`ux-designer`).
- `BestDay` en `Rating` in `PublicProfile` mogen weg als niets anders ze gebruikt.

## Notities

- 2026-11-04: gebouwd als `Shared/PlayerKeyStats`: drie grote tegels met icoon, zowel op het profiel van een andere speler als op je eigen spelersfiche (voorstel bij vraag 1). Online rating blijft zichtbaar in het Online-klassement.
