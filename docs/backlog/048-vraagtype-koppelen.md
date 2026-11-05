# 048 – Vraagtype "Koppelen": trek de juiste lijnen

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** M (bouw M, inhoud S dankzij bestaande data)
- **Aangemaakt:** 2026-11-04
- **Bron:** brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

Elk bestaand type vraagt één antwoord. Koppelen vraagt vijf kleine beslissingen die samen één puzzel vormen: als je er drie zeker weet, volgen de andere twee door eliminatie. Dat geeft een ander ritme, en het voelt op een gsm goed aan (tikken en lijnen trekken in plaats van typen).

Er is veel inhoud die al bestaat en die we kunnen hergebruiken: rugnummers, clubs uit de carrièrepaden, landen en posities uit de spelersdatabase.

## Wat

- Links staan 5 items, rechts 5 items in een andere volgorde.
- Je tikt links en dan rechts om ze te koppelen (een lijn verschijnt). Opnieuw tikken maakt de koppeling los.
- Als alles gekoppeld is, bevestig je. De juiste lijnen kleuren groen, de foute rood met de juiste ernaast.

### Mogelijke sets

| Links | Rechts | Bron |
|---|---|---|
| Speler | Rugnummer bij de Rode Duivels | `rugnummer.json` |
| Speler | Club waar hij doorbrak | carrièrepaden / spelers |
| Club | Stadion | nieuw (klein) |
| Club | Bijnaam | 046 |
| Gouden Schoen-winnaar | Jaar | nieuw (klein) |
| Trainer | Kampioenstitel (club + seizoen) | nieuw |

### Voorstel spelregels

- **100 punten** per vraag: 20 per juiste koppeling, met een tijdsfactor op het geheel (zelfde verloop als andere types, 45 seconden omdat het meer werk is).
- Geen keuzes-hulp: het type *is* al meerkeuze.
- **Elke set heeft één oplossing:** geen twee spelers met hetzelfde rugnummer in één set, geen twee clubs met hetzelfde stadion, enz. De server controleert dat bij het samenstellen.
- Server-autoriteit zoals altijd: de client krijgt de twee kolommen in een geschudde volgorde, zonder de koppeling. De server beoordeelt de ingediende paren.

## Open vragen

1. **Welke sets eerst?** Voorstel: speler ↔ rugnummer en speler ↔ club, omdat die inhoud er al is.
2. **Vaste sets in een vragenbank, of door de server samengesteld** uit bestaande data (bv. 5 willekeurige spelers met een rugnummer)? Samenstellen geeft eindeloos veel vragen, vaste sets geven betere controle op moeilijkheid en thema.
3. **Punten:** 20 per juiste koppeling, of alles-of-niets met een bonus? Gedeeltelijke punten zijn vriendelijker, maar 3 juist + 2 verwisseld is dan altijd 60.
4. **4, 5 of 6 paren?** 5 past op een gsm van 375 px; 6 wordt krap.
5. **Interactie:** tikken links-rechts, of slepen? Tikken is toegankelijker en werkt beter met "minder beweging".
6. **Online:** speelbaar in een duel, of te traag voor snelle online rondes?

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Koppelen`, regels in `QuestionRules` (aantal paren, punten per paar, tijd), DTO met twee geschudde kolommen met ID's, antwoord-DTO met de gekozen paren.
- **Server:** sets samenstellen of lezen, uniciteit controleren, paren beoordelen (nooit de oplossing vóór het indienen naar de client).
- **Client:** twee kolommen met kaartjes, SVG-lijnen ertussen, toegankelijk via toetsenbord en schermlezer ("Kevin De Bruyne gekoppeld aan 7").
- **Inhoud:** eerst hergebruik; nieuwe kleine lijsten (stadions, Gouden Schoen) via `speler-redacteur` met bronnen.
- **Tests:** beoordeling per paar, uniciteit in een set, geschudde volgorde verraadt de oplossing niet, daglimiet.
- **Controle:** `spelregel-reviewer` (lekt de oplossing niet?), `mobiel-tester` op 375 px.

## Notities
