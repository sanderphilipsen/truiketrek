# 058 – Vraagtype "Kraslot": kras je eigen tips vrij

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** M (bouw M: krasinteractie, inhoud S dankzij bestaande tips)
- **Aangemaakt:** 2026-11-04
- **Bron:** brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

Bij *Wie ben ik?* bepaalt de app in welke volgorde de tips komen. Bij het Kraslot **kies je zelf** welke tip je wil zien. Dat maakt er een kleine strategie van: kras je de tip die het meest zegt ("nationaliteit"), of de tip die het minst verraadt maar wel genoeg is? Het krassen zelf is een tastbaar, plezierig gebaar op een gsm, net als een echt kraslot.

## Wat

- Je ziet een kraslot met **9 vakjes** in een raster van 3×3. Op elk vakje staat alleen een **label**: *Land*, *Positie*, *Eerste club*, *Rugnummer*, *Geboortejaar*, *Grootste prijs*, *Bijnaam*, *Laatste transfer*, *Weetje*.
- Je **krast met je vinger** een vakje vrij, en de tip verschijnt.
- Je kan op elk moment antwoorden. Hoe **minder** je gekrast hebt, hoe **meer** punten.
- Na het antwoord gaan alle vakjes open, met de speler in het midden.

### Voorstel spelregels

- **100 punten** per vraag, mixbaar, ook online.
- Elk gekrast vakje kost punten, maar **niet elk vakje kost evenveel**: een vakje dat veel verraadt (*Land*, *Bijnaam*) kost meer dan een vaag vakje (*Geboortejaar*). Zo is de afweging echt.
- Voorstel: start op 100, −8 tot −20 per vakje, ondergrens 20. Tijdslimiet 45 seconden.
- −5 per fout antwoord, zoals bij Het Gat.
- Server-autoriteit zoals altijd: de tekst van een vakje komt **pas van de server als je begint te krassen** (de client kent alleen de labels). De server houdt bij welke vakjes gekrast zijn en rekent de punten.

## Open vragen

1. **Vaste labels of per speler?** Altijd dezelfde 9 labels (voorspelbaar, je leert een strategie) of per speler andere (meer variatie)?
2. **Kosten per vakje:** vast per label, of afhankelijk van hoeveel het voor deze speler verraadt (een bijnaam als "De Kaiser" verraadt alles)? Het tweede is eerlijker, maar vraagt een inschatting per tip (`moeilijkheid-inschatter`).
3. **Ook een "jackpot"-vakje?** Bv. één verborgen vakje dat een bonus geeft of een tip gratis laat zien, zoals op een echt kraslot. Leuk, maar wordt het dan een gok?
4. **Krassen of tikken?** Krassen is het leukst, maar minder toegankelijk. Voorstel: krassen, met tikken als alternatief (en altijd tikken bij "minder beweging" of toetsenbordbediening).
5. **Ook voor clubs en stadions**, of alleen spelers?
6. **Online:** beide spelers krijgen hetzelfde kraslot; zie je wat de ander krast? (Spannend, maar dan kan je meekijken.)

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Kraslot`, regels in `QuestionRules` (kost per label, ondergrens, tijd), een DTO met alleen de 9 labels.
- **Server:** tips komen uit de bestaande spelersdatabase (velden die er al zijn: land, positie, clubs, rugnummer, ...) aangevuld met een veld per label waar nodig. Een aanroep "kras vakje X" geeft die ene tip terug en registreert het; beoordeling met `AnswerMatcher`.
- **Client:** een kraslaag op een `<canvas>` met een zilveren textuur; als ±40% van een vakje weggekrast is, gaat het helemaal open en vraagt de client de tip op. Tikken als alternatief. (`ux-designer`, `animatie-bouwer`)
- **Inhoud:** eerst bestaande data; `speler-redacteur` vult ontbrekende velden aan (bijnaam, weetje). Zie ook [046 Bijnaam](046-vraagtype-bijnaam.md).
- **Tests:** tips lekken niet vóór het krassen, punten per gekrast vakje, ondergrens, daglimiet.
- **Controle:** `spelregel-reviewer` (lekt niets naar de client?), `mobiel-tester` (krassen op 375 px).

## Notities
