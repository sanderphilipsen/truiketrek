# 049 – Vraagtype "Tijdmachine": het voetbal van één dag

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** M (bouw S–M, inhoud M)
- **Aangemaakt:** 2026-11-04
- **Bron:** out-of-the-box-brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

Elk bestaand type vraagt één feit. De Tijdmachine zet je op een datum en vraagt hoe de voetbalwereld er die dag uitzag: wie was bondscoach, wie stond bovenaan, waar speelde de beste Belg? Dat test een ander soort kennis: niet "wat gebeurde er?", maar "hoe zat alles in elkaar op dat moment?". Het geeft ook een gevoel van nostalgie ("ah, dat was de tijd van ...").

Een datum koppelt mooi aan specials (jubilea, verjaardagen van een historische match) en aan de daily ("vandaag 20 jaar geleden").

## Wat

- Je ziet een groot datumscherm, als een tijdmachine die landt: **12 maart 2005**.
- Daarna volgen **3 snelle deelvragen** over die dag, telkens met 4 keuzes (of intypen, zie open vragen).
- Na de drie deelvragen zie je een klein "krantje van die dag" met de juiste antwoorden en één extra weetje.

### Voorbeeld

> **⏳ 12 maart 2005**
> 1. Wie is bondscoach van de Rode Duivels?
> 2. Welke ploeg staat bovenaan in de Belgische hoogste klasse?
> 3. Bij welke club speelt [speler]?
>
> *(Alleen om de vorm te tonen. Datum en vragen zijn niet gecontroleerd. De echte inhoud komt met bronnen.)*

### Soorten deelvragen

Deelvragen worden zo veel mogelijk afgeleid uit **tijdlijnen**: per onderwerp een lijst met periodes (van–tot). Zo maakt één tijdlijn vragen voor elke datum.

| Tijdlijn | Deelvraag |
|---|---|
| Bondscoaches België (en grote landen) | Wie is bondscoach? |
| Trainers van de grote Belgische clubs | Wie is trainer van [club]? |
| Clubs per speler (carrièrepaden) | Bij welke club speelt [speler]? |
| Leider van de competitie | Wie staat bovenaan? *(per speeldag nodig, zie open vragen)* |
| Laatste winnaar Gouden Schoen / Gouden Bal / Champions League | Wie is de regerende winnaar? |
| Kapitein Rode Duivels | Wie is kapitein? |

### Voorstel spelregels

- **100 punten** per vraag: ±33 per deelvraag, met een tijdsfactor (20 seconden per deelvraag).
- Mixbaar, ook online.
- **Datum kiezen:** de server kiest een datum waarop alle drie de deelvragen een eenduidig antwoord hebben (geen datum op de dag van een trainerswissel of transfer).
- Server-autoriteit zoals altijd: de client krijgt de datum en de deelvragen, nooit de antwoorden.

## Open vragen

1. **Keuzes of intypen?** Keuzes houden het tempo hoog; intypen is moeilijker en levert meer op. Of: intypen met de mogelijkheid om keuzes te vragen voor de helft, zoals bij Het Gat.
2. **Welke periode?** Voorstel: vanaf 1990, zodat de meeste spelers het bewust meegemaakt hebben. Oudere datums alleen in specials?
3. **Leider van de competitie:** dat vraagt een stand per speeldag, wat veel inhoud is. Weglaten, of beperken tot "regerend kampioen"?
4. **Vaste vragen of samengesteld?** Uit tijdlijnen samenstellen geeft eindeloos veel combinaties; vaste "dagen" (handgemaakt rond een bekende datum) geven betere verhalen. Of allebei: samengesteld in de daily, handgemaakt in specials.
5. **Wanneer is het een "eenduidig" antwoord?** Bv. een interim-bondscoach of een speler die op huurbasis speelt: tellen we de huurclub of de eigenaar?
6. **"Vandaag X jaar geleden"** als vaste dagvariant in de daily?

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Tijdmachine`, regels in `QuestionRules`, een DTO met datum en deelvragen (en keuzes), antwoord-DTO met drie antwoorden.
- **Server:** tijdlijnen in een nieuwe map of bestand (`Data/timelines/*.json` of `tijdmachine.json`), met periodes van–tot en bron. Een service die voor een datum de geldige deelvragen opzoekt, er drie kiest en afleiders maakt uit dezelfde tijdlijn (andere trainers/clubs uit dezelfde jaren). Carrièrepaden kunnen hergebruikt worden als de data er al met jaren in staat.
- **Client:** landingsanimatie van de datum (`animatie-bouwer`), drie deelvragen na elkaar, krantje op het einde.
- **Inhoud:** `speler-redacteur` bouwt de tijdlijnen met bronnen, `inhoud-controleur` controleert de randen (data van wissels). Tijdlijnen van trainers en coaches zijn tijdgevoelig: `asOf` zetten zodat `inhoud-onderhoud` ze bijhoudt.
- **Tests:** datumkeuze (nooit op een wisseldag), afleiders nooit gelijk aan het antwoord, beoordeling per deelvraag, daglimiet.

## Notities
