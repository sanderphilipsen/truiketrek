# 046 – Vraagtype "Bijnaam": wie zit erachter?

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** S (bouw), M (inhoud)
- **Aangemaakt:** 2026-11-04
- **Bron:** brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

Bijnamen zijn voetbalfolklore: supporters gebruiken ze vaker dan de echte naam, en een bijnaam herkennen voelt als "ik ken het voetbal". Het is een snelle vraag met een duidelijk antwoord, dus ze past goed in snelvuur, de daily en online.

Bouwen kost weinig: het antwoord is een speler die al in de spelersdatabase staat, en `AnswerMatcher` herkent de naam al.

## Wat

- Je ziet een bijnaam, eventueel met één klein zetje (land of positie).
- Je typt de speler (of de trainer), of vraagt 4 keuzes voor de helft van de punten.
- Na het antwoord zie je in één zin waar de bijnaam vandaan komt.

### Voorbeeld

> **"De Kaiser"**
> *Duitser · verdediger*
>
> → Franz Beckenbauer. *Kreeg de bijnaam na ...* (uitleg met bron)
>
> *(Alleen om de vorm te tonen. De echte inhoud komt met bronnen.)*

### Voorstel spelregels

- **100 punten** per vraag, mixbaar, ook online. Zelfde tijd en puntenverloop als Het Gat: 30 seconden, 100 → 50 (sneller = meer), −5 per fout antwoord, de helft met de keuzes.
- **Afleiders** bij de keuzes: spelers van hetzelfde land en dezelfde generatie of positie, zodat de keuzes niet te makkelijk worden.
- Server-autoriteit zoals altijd: de client krijgt de bijnaam en het zetje, nooit de speler.

## Open vragen

1. **Alleen spelers, of ook trainers, clubs en stadions?** ("De Bende van Mauve", "Les Rouches", "De Kathedraal".) Clubs zouden een tweede soort antwoord betekenen (clubaliassen bestaan al via Het Gat).
2. **Verhouding Belgisch / internationaal.** Belgische bijnamen zijn het leukst voor een Vlaamse fan, maar er zijn er minder die iedereen kent.
3. **Zetje of niet?** Zonder zetje is het pure herkenning (moeilijker); met zetje haal je meer spelers binnen bereik. Of het zetje pas tonen na 10 seconden, voor minder punten.
4. **Waar komt de inhoud?** Een veld `nicknames` bij de speler in `Data/players/*.json` (dan kan Wie ben ik er ook een tip van maken), of een aparte vragenbank `bijnaam.json` met uitleg en bron per bijnaam.
5. **Bijnamen die niet uniek zijn** (meerdere "El Niño's", "De Witte Pelé"): weglaten, of met het zetje de juiste aanwijzen en meerdere antwoorden goedkeuren?
6. **Spotnamen** die beledigend kunnen zijn: alleen bijnamen die de speler zelf of de pers positief gebruikt.

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Bijnaam`, regels in `QuestionRules`, een DTO met bijnaam en zetje.
- **Server:** inhoud lezen (zie open vraag 4), beoordelen met `AnswerMatcher` tegen de spelersnaam en aliassen, afleiders kiezen bij het samenstellen van de reeks.
- **Client:** grote bijnaam centraal als een spandoek, invulveld eronder, uitleg na het antwoord.
- **Inhoud:** `speler-redacteur` met bron per bijnaam, `inhoud-controleur`, `moeilijkheid-inschatter`. Doel om mee te starten: ±80 bijnamen.
- **Tests:** beoordeling met aliassen, afleiders nooit gelijk aan het antwoord, daglimiet.

## Notities
