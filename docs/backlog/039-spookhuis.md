# 039 – Het Spookhuis: vluchten of verder?

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** L
- **Aangemaakt:** 2026-10-28
- **Bron:** vraag van de eigenaar naar een eigen speltype voor Halloween

## Waarom

De Halloween Special heet al "Het Spookhuis" ([Spookhuis.cs](../../src/VoetbalQuiz.Shared/Spookhuis.cs)), maar dat is nu alleen aankleding: elke vraag krijgt een kamer, en de vragen, de volgorde en de punten zijn die van een gewone special. Met dit type wordt het Spookhuis echt speelbaar. Het voegt iets toe wat de app nog niet heeft: **gokken op je eigen kennis**. Na elke kamer kies je of je met je buit vlucht of verder gaat. Dat geeft spanning die bij Halloween past ("durf jij de kelder in?"), en je praat erover na: "ik had 700 en ben toch verder gegaan…".

Nieuwe inhoud is bijna niet nodig: de kamertags (`spookgoal`, `vloek`, `duivels`, `monster`, `remontade`) en de spelers met tag `halloween` bestaan al.

## Wat

- **Een solo-dag** (`Alone`, zoals de Detectivedag): één tocht door het Spookhuis vult de hele dag (max. 1000).
- **Vijf kamers na elkaar**, elk met één vraag:

  | Kamer | Inhoud | Waard |
  |---|---|---|
  | 1 | een themakamer (willekeurig uit de vijf) | 100 |
  | 2 | een andere themakamer | 150 |
  | 3 | een andere themakamer | 200 |
  | 4 | een andere themakamer | 250 |
  | 5 | **De kelder 🎂**: "Wie ben ik?" van een speler die op Halloween jarig is | 300 |
  | | **samen** | **1000** |

  De vraag in een themakamer is een gewone vraag uit de vragenbank met die kamertag (snelvuur, raad het jaar, wie hoort er niet bij of emoji), met de gewone tijd van dat type. Alle spelers krijgen dezelfde kamers en vragen, zoals in de daily.
- **Na elke juiste kamer** (behalve de laatste) kies je:
  - 🏃 **Vluchten**: de tocht stopt, je houdt je buit.
  - 🕯️ **Verder**: je opent de volgende deur. Je ziet vooraf alleen de naam en emoji van de kamer, niet de vraag.
- **Fout of tijd op: het spook pakt je.** De tocht stopt en je houdt **de helft van je buit** (afgerond op 10).
- **Eén pompoenlamp 🎃 per tocht.** De eerste fout blaast de lamp uit in plaats van je te laten pakken: die kamer brengt 0 op, maar je mag opnieuw kiezen tussen vluchten en verder. De lamp is dus een vangnet, geen gratis punten.
- **Na de tocht:** het plan van het huis, met per kamer de vraag, je antwoord en het juiste antwoord. Ook de kamers waar je niet meer kwam, worden getoond, zodat je ziet wat je hebt laten liggen ("de kelder was Ronald Koeman…").

### Waarom de helft houden en niet alles verliezen

Een speler die elke vraag met kans *p* juist heeft, wint met verder gaan als *p* × kamerwaarde groter is dan wat hij bij een fout verliest. Daaruit volgt de minimale kans om verder te gaan:

| Beslissing | Buit | Volgende kamer | Bij "helft houden" | Bij "alles kwijt" |
|---|---|---|---|---|
| naar kamer 2 | 100 | 150 | p > 25 % | p > 40 % |
| naar kamer 3 | 250 | 200 | p > 38 % | p > 56 % |
| naar kamer 4 | 450 | 250 | p > 47 % | p > 64 % |
| naar de kelder | 700 | 300 | p > 54 % | p > 70 % |

Met "helft houden" is verder gaan in het begin bijna altijd slim, en wordt het pas aan het einde echt twijfelen. Met "alles kwijt" kiezen de meeste spelers al na twee kamers voor vluchten, en dan zien maar weinig spelers de kelder. Daarom stel ik de helft voor. Laat `spel-econoom` dit nog doorrekenen, ook met de lamp erbij.

## Open vragen

1. **Wanneer speelbaar?** Alleen als dag van de Halloween Special (rond 31/10), of ook in de weekplanning zoals de Detectivedag? Voorstel: alleen in de special, zodat het iets bijzonders blijft.
2. **Wat als het spook je pakt:** de helft houden (voorstel), alles kwijt, of alleen de buit van de laatste kamer kwijt?
3. **De pompoenlamp:** behouden als vangnet, of weglaten voor de puurste spanning?
4. **Types met deelpunten** (Raad het jaar, "Wie ben ik?" in de kelder): wanneer heb je een kamer "overleefd"? Voorstel: met minstens de helft van de punten van die vraag; de kamer brengt dan kamerwaarde × jouw aandeel op (bv. 60 % bij Raad het jaar in kamer 3 = 120).
5. **Mag je vóór de eerste deur al vluchten?** Voorstel: nee, kamer 1 is altijd verplicht (anders is 0 punten een "keuze").
6. **Meerdere dagen:** loopt de special meerdere dagen, dan elke dag een nieuwe tocht met andere vragen? Elke tocht verbruikt 4 kamervragen en 1 jarige speler.
7. **Badge?** Bv. **Spookjager**: de kelder gehaald zonder je lamp te gebruiken. En/of **Lafaard met lef**: gevlucht met precies 700.
8. **Academie en online:** voorstel Academie ja (een gemiste tocht naspelen, zoals de Detectivedag), online nee.
9. **De huidige aankleding:** blijft de gewone Halloween-mix met kamers bestaan naast dit type (bv. als terugval als de voorraad te klein is), of vervangt het type die mix?
10. **Timing:** Halloween is za 31/10/2026. Een nieuw type met regels, server, scherm, tests en deploy in drie dagen is krap. Bouwen we het rustig voor **Halloween 2027**, of proberen we een uitgeklede versie (zonder lamp en badge) nog dit jaar?

## Voorraad (geteld op 2026-10-28)

Vragen met tag `halloween` per kamer, goedgekeurd (+ in review):

| Kamer | approved | review |
|---|---|---|
| 👻 Spookgoals | 4 | 3 |
| 🧿 De vloek | 4 | 2 |
| 😈 Duivels | 2 | 5 |
| 🧛 Monsters | 2 | 5 |
| 🧟 Uit de dood opgestaan | 3 | 3 |

Voor één tocht is dat ruim genoeg. Voor meerdere dagen of jaren zonder herhaling moet de voorraad groeien: per kamer minstens 6 goedgekeurd. Dat kunnen `speler-redacteur` en `inhoud-controleur` aanvullen. Er zijn ± 12 spelers met tag `halloween` (de kelder); hun status nog nakijken. Het regressieverslag van 26/10 meldt dat er review-vragen in het Spookhuis terechtkomen: dit type mag **alleen `approved`** gebruiken.

## Aanpak

- **Shared:** nieuw `QuestionType.Spookhuis` in `QuestionTypes.All` met `Alone: true`. De regels (kamerwaarden 100–300, helft houden, één lamp, overleefd vanaf 50 %) in `QuestionRules` of een eigen `SpookhuisRules`, naast de bestaande `Spookhuis`-kamers. `SpecialTemplates`: de Halloween-template krijgt als `Types` `[Spookhuis]`.
- **Server-autoriteit:** de server kiest de kamers en vragen, stuurt een vraag pas door nadat "verder" is vastgelegd, en kent de juiste antwoorden van de kamers die nog niet open zijn nooit aan de client toe. De keuze vluchten/verder, de lamp en de buit worden op de server bewaard en berekend. Een herladen pagina zet de tocht voort waar hij was, en het gesloten huis kan niet opnieuw. Vermoedelijk is een tabel of kolom nodig voor de toestand van de tocht → skill `ef-migratie`.
- **Hergebruik:** de vragen van een kamer worden gespeeld met de bestaande componenten per type (`QuestionPlay`/`QuestionAnswer`). Nieuw is alleen het scherm rond die vragen: de gang met deuren, de buit, de lamp en de knoppen.
- **Client:** het gangscherm laten ontwerpen door `ux-designer` (met de Halloween-sfeer uit `sfeer.css`). `animatie-bouwer` voor het openen van een deur, de lamp die uitgaat en het spook dat je pakt (met respect voor "minder beweging").
- **Tests (`test-bouwer`):** puntentelling per scenario (vluchten na elke kamer, gepakt met en zonder lamp, deelpunten), nooit boven 1000, geen vraag zonder "verder", geen tweede tocht.
- Volg de skill `nieuw-vraagtype`; laten nakijken door `spel-econoom` (getallen) en `spelregel-reviewer` (server-autoriteit, daglimiet).

## Notities

- 2026-10-28: concept opgesteld op vraag van de eigenaar. Verwant: [023 Inzetdag](023-inzetdag.md) (ook risico op eigen kennis, maar met punten inzetten in plaats van vluchten) en [022 Detectivedag](022-detectivedag.md) (zelfde soort solo-dag).
- 2026-10-30: gebouwd voor Halloween 2026, maar niet op tijd gedeployed. Op 2026-10-31 is alle code weggegooid (niets gecommit). Keuzes van de eigenaar, voor een volgende keer: gepakt = helft houden, de pompoenlamp zit erin, de Halloween-mix wordt volledig vervangen. Verder standaard: enkel in de special (thema `halloween`), kamer 1 verplicht, overleefd vanaf 50 % met kamerwaarde × aandeel, één tocht per special, geen badge, online nee, de academie speelt de tocht niet na.
