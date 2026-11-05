# 047 – Vraagtype "Voetbalfamilie"

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** M (bouw S–M, inhoud M)
- **Aangemaakt:** 2026-11-04
- **Bron:** brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

Voetbal zit vol families: broers in dezelfde ploeg, zonen die in de voetsporen van hun vader treden, neven bij rivaliserende clubs. In België ligt dat dicht bij huis (de Hazards, de Mpenza's, ...), en het is een soort weetje dat fans graag delen. Geen enkel bestaand type vraagt naar de verbanden *tussen* spelers.

## Wat

Twee varianten, op te nemen als één vraagtype met een subsoort:

**A. Wie is familie van …?**
> *Mijn broer speelde bij Chelsea en Real Madrid. Ik speelde onder meer bij Lille en Chelsea. Wie ben ik?*
> → een speler typen, of 4 keuzes voor de helft van de punten.

**B. Welke familie zoeken we?**
> *Vader: verdediger van wereldformaat. Zoon 1: aanvaller bij Inter. Zoon 2: speelt in de Bundesliga.*
> → de familienaam typen.

Na het antwoord zie je de stamboom: alle bekende voetballers uit die familie met hun relatie (vader, broer, neef, ...).

*(Voorbeelden alleen om de vorm te tonen. De echte inhoud komt met bronnen.)*

### Voorstel spelregels

- **100 punten** per vraag, mixbaar, ook online. 30 seconden, 100 → 50 (sneller = meer), −5 per fout antwoord, de helft met de keuzes.
- **Afleiders** in variant A: andere spelers van dezelfde familie zijn **geen** afleider (te verwarrend), wel spelers van hetzelfde land, dezelfde club en dezelfde generatie.
- Server-autoriteit zoals altijd: de client krijgt de tips, nooit de namen.

## Open vragen

1. **Welke variant(en)?** A, B, of allebei als subsoort. A is dichter bij Wie ben ik; B is origineler maar heeft minder inhoud.
2. **Welke relaties tellen?** Alleen vader/zoon en broers, of ook neven, ooms, schoonfamilie? Hoe verder, hoe moeilijker en hoe meer kans op fouten in de inhoud.
3. **Ook vrouwenvoetbal en trainers?** (Vader trainer, zoon speler, enz.)
4. **Antwoord in variant A:** één speler goed, of elk familielid dat aan alle tips voldoet? Tips moeten zo geschreven zijn dat er maar één antwoord past.
5. **Opslag:** een eigen vragenbank `familie.json` met de familie en de leden, of een veld `family` bij de spelers in `Data/players/*.json` (dan kan de stamboom ook elders in de app verschijnen, bv. op de spelersfiche)?
6. **Hoeveel families zijn er genoeg?** Schatting nodig van `speler-redacteur` vóór we bouwen: met minder dan ±40 bruikbare families wordt het een special in plaats van een vast type.

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Familie`, regels in `QuestionRules`, een DTO met de tips (en subsoort).
- **Server:** vragenbank lezen, beoordeling met `AnswerMatcher` (spelersnaam in A, familienaam met varianten in B), afleiders bij het samenstellen van de reeks.
- **Client:** tips als kaartjes, na het antwoord een kleine stamboom die openklapt (`animatie-bouwer`).
- **Inhoud:** `speler-redacteur` met bronnen per relatie, `inhoud-controleur`, `moeilijkheid-inschatter`.
- **Tests:** beoordeling, afleiders nooit uit dezelfde familie, daglimiet.

## Notities
