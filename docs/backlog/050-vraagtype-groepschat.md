# 050 – Vraagtype "De Groepschat": welke ploeg is dit?

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** M (bouw M, inhoud M: elke chat is handwerk)
- **Aangemaakt:** 2026-11-04
- **Bron:** out-of-the-box-brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

Je leest mee in een verzonnen groepschat van een ploeg, en uit de berichten moet je afleiden welke ploeg en welk seizoen het is. Het is een verhaal in plaats van een rijtje tips: grappig, herkenbaar en makkelijk om te delen ("haha, kijk deze"). Het past bij de humor van de app en is een vorm die geen andere voetbalquiz heeft.

## Wat

- Het scherm ziet eruit als een chat-app: groepsnaam bovenaan (verborgen, bv. "⚽ De mannen 🏆"), berichten verschijnen één voor één met een "typt..."-animatie.
- Hoe langer je wacht, hoe meer berichten er komen en hoe duidelijker het wordt; maar hoe minder punten.
- Je kunt op elk moment antwoorden: de **ploeg** en het **seizoen** (of het toernooi).
- Na het antwoord verschijnt de echte groepsnaam en per bericht een korte uitleg van de hint.

### Voorbeeld van de vorm

> **⚽ De mannen 🏆**
> **Kapitein:** Wie regelt er nog sneeuwkettingen voor de bus? 🥶
> **Keeper:** Ik heb die van mijn schoonvader
> **Spits:** Zondag 2 goals en ik heb nog altijd geen rugnummer dat ik wil 😤
> **Trainer:** Training morgen 10u. Wie te laat is, betaalt de frietjes
> ...
>
> *(Alleen om de vorm te tonen. Echte chats bevatten alleen hints die op feiten berusten, met bron.)*

### Huisregels voor de inhoud

- **Elke hint berust op een feit** (met bron): een uitslag, een transfer, een stadion, een blessure die in de pers stond, een bekende anekdote.
- **De berichten zijn zichtbaar verzonnen.** Bovenaan staat een vaste melding: *"Gespeelde chat. De hints kloppen, de berichten zijn verzonnen."*
- **Afzenders zijn rollen** ("Kapitein", "Keeper", "Nummer 10", "Trainer"), geen echte namen. We leggen geen echte spelers woorden in de mond.
- **Niets kwetsends of privé:** geen privéleven, gezondheid buiten bekende sportblessures, geen gerechtelijke zaken, geen spot met supporters of andere clubs die over de grens gaat.

### Voorstel spelregels

- **100 punten** per vraag: 60 voor de ploeg, 40 voor het seizoen (of het jaar van het toernooi), met een factor die daalt per getoond bericht (bv. 6–8 berichten in totaal).
- Ploeg: intypen met clubaliassen (bestaan al via Het Gat). Seizoen: kiezen uit een lijst of intypen.
- Server-autoriteit: de server stuurt berichten één voor één door, nooit vooraf de hele chat of het antwoord.

## Open vragen

1. **Alleen clubs, of ook nationale ploegen op een toernooi?** (Rode Duivels op het WK 2018 is een sterk verhaal.)
2. **Ploeg én seizoen raden, of alleen de ploeg** met het seizoen als bonus?
3. **Berichten automatisch of op tikken?** Automatisch geeft spanning; tikken is rustiger en toegankelijker.
4. **Mixbaar in de daily, of alleen in specials?** De chats zijn handwerk; met weinig voorraad werkt het beter als een speciale ronde.
5. **Ook online?** Twee spelers lezen dezelfde chat en de snelste juiste wint. Kan heel leuk zijn, maar vraagt een eigen flow.
6. **Delen:** een "deel deze chat"-knop na het antwoord (screenshot zonder de oplossing)?
7. **Juridisch en smaak:** is de melding "gespeelde chat" en het werken met rollen genoeg, of houden we het bij oude ploegen (bv. minstens 5 jaar geleden)?

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Groepschat`, regels in `QuestionRules` (aantal berichten, puntenverloop), een DTO per bericht (rol, tekst, emoji), antwoord-DTO met ploeg en seizoen.
- **Server:** vragenbank `groepschat.json` (berichten in volgorde, per bericht een uitleg en bron, antwoord ploeg + seizoen + aliassen). Berichten één voor één vrijgeven (zoals de tips bij Wie ben ik).
- **Client:** chatscherm met bubbels, "typt..."-animatie, uitlegmodus na het antwoord (`ux-designer`, `animatie-bouwer`).
- **Inhoud:** `speler-redacteur` schrijft de chats met bronnen per hint, `inhoud-controleur` controleert de feiten en de huisregels. Om mee te starten: ±20 chats.
- **Tests:** berichten lekken niet vooruit, beoordeling met clubaliassen, puntenverloop per getoond bericht, daglimiet.

## Notities
