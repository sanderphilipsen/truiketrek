# 045 – Vraagtype "Eindstand": wie ontbreekt?

- **Soort:** feature
- **Status:** bezig (gecommit 2026-11-05 samen met De Weegschaal; Belgische competitie nog aan te vullen)
- **Prioriteit:** midden
- **Moeite:** M (bouw S–M dankzij Het Gat, inhoud M)
- **Aangemaakt:** 2026-11-03
- **Bron:** brainstorm nieuwe vraagtypes (2026-11-03), aangepast door de eigenaar: niet "raad het seizoen", maar één ploeg uit de stand invullen

## Waarom

Een eindklassement is een stukje voetbalgeheugen: wie weet nog wie in 2008-09 derde werd achter Standard en Anderlecht? Je kent de grote namen en moet het gat ertussen terugvinden. Het geeft hetzelfde "ah ja!"-moment als [Het Gat](043-vraagtype-tussenstation.md), maar dan over ploegen en seizoenen in plaats van spelers.

De bouw is klein. De mechaniek is die van Het Gat (club intypen, of 4 keuzes voor de helft van de punten), en de aliaslijst voor clubnamen bestaat al. Eén tabel geeft tot zes vragen, telkens met een ander gat.

## Wat

- Je ziet de competitie, het seizoen en de top 6 van de eindstand met **alleen de punten**.
- Eén plaats is leeg. Je typt de ploeg die daar hoort, of vraagt 4 keuzes voor de helft van de punten.
- Na het antwoord klapt de volledige rij open.
- Ook met **groepen van België** op een WK of EK (4 landen) en in de kwalificatie (5–6 landen, alleen de top 3 kan leeg zijn): je typt het land. Zie de beslissingen voor de details.

### Voorbeeld

> **Jupiler Pro League 2008-09 · eindstand**
> 1. Standard – 77
> 2. Anderlecht – 77
> 3. **?** – 61
> 4. Club Brugge – 59
> 5. Genk – 51
> 6. Gent – 50
>
> *(Alleen om de vorm te tonen: ploegen, volgorde en punten zijn niet gecontroleerd. De echte inhoud komt met bronnen.)*

### Voorstel spelregels

- **100 punten** per vraag, 10 per dag, mixbaar, ook online. Zelfde tijd en puntenverloop als Het Gat: 30 seconden, 100 → 50 (sneller = meer), −5 per foute ploeg, de helft met de keuzes.
- **Afleiders** bij de keuzes: ploegen uit dezelfde competitie en hetzelfde seizoen die net buiten de top 6 eindigden (bij een groep: landen van hetzelfde toernooi). Nooit een ploeg die al zichtbaar in de tabel staat.
- **Gatkeuze** door de server, deterministisch per dag, binnen de plaatsen die mogen (bij kwalificatiegroepen alleen 1–3, en België nooit; per tabel opgeslagen als `maxHidden` en een lijst met ploegen die nooit leeg mogen, of iets gelijkaardigs). De moeilijkheid volgt uit de plaats en het seizoen: de kampioen weglaten is makkelijk, een vijfde plaats van lang geleden moeilijk.
- **Spoiler:** twee vragen uit dezelfde tabel komen niet in dezelfde reeks.
- Server-autoriteit zoals altijd: de client krijgt de tabel zonder de ontbrekende naam.

## Beslissingen

### 2026-11-03

1. **Play-offs:** sinds 2009-10 tonen we de stand **na de play-offs**, de eindrangschikking zoals supporters ze onthouden (kampioen bovenaan).
2. **Info naast de ploeg:** **alleen de punten**.
3. **Gaten:** **één** per vraag.

### 2026-11-04

4. **Welke tabellen** (vervangt de keuze "ook WK/EK-groepen" van 03/11):

   | Bron | Welke seizoenen | Rijen | Welke plaats mag leeg |
   |---|---|---|---|
   | Belgische hoogste klasse | de laatste **26 seizoenen** (2000-01 t/m 2025-26) | top 6 (zie 5) | elke |
   | Premier League, La Liga, Serie A, Bundesliga, Eredivisie | alleen recente | top 6 | elke |
   | WK- en EK-groepen | alleen groepen **met België** | 4 | elke, **behalve België** |
   | WK- en EK-kwalificatiegroepen | alleen **recente**, alleen groepen **met België** | hele groep (5–6) | alleen **plaats 1, 2 of 3**, **behalve België** |

   Bij kwalificatiegroepen mag het gat nooit lager dan plaats 3 liggen, anders wordt het te moeilijk (wie werd vijfde in de groep van België?). In een groep met België is **België nooit het gat** (beslist op 04/11).
5. **Seizoenen met 4 play-offploegen** (Play-off 1 in 2020-21 t/m 2022-23): alleen de **top 4** tonen, met hun play-offpunten. Zo blijven alle punten in één tabel vergelijkbaar. 2019-20 (corona, geen play-offs) toont de stand na de reguliere competitie.
6. **Namen en fusies:** de naam van **toen** is altijd goed, de **huidige** naam ook als het duidelijk dezelfde club is (Germinal Beerschot → Beerschot, West-Duitsland → Duitsland). Bij twijfel alleen de naam van toen.
7. **Gelijke punten:** we tonen de officiële volgorde en geven geen extra tie-breakinfo.
8. **Naam:** "Eindstand" (`QuestionType.Eindstand`).

9. **"Recent"** (beslist op 04/11): buitenlandse competities vanaf **2016-17**, kwalificatiegroepen vanaf de **kwalificatie voor het WK 2006** (11 campagnes, t/m de kwalificatie voor het WK 2026).

### 2026-11-05

10. **Hoogstens 2 buitenlandse tabellen per reeks** (daily en special), want een buitenlandse stand is pittig voor een Vlaamse fan. "Belgisch" = een tabel met de tag `belgie` of `rode-duivels` (`QuestionRules.EindstandMaxBuitenland`, `EindstandBuitenland`). Een special met het thema van de tabel (bv. `premier-league`) telt die tabellen niet mee. Zijn er te weinig Belgische tabellen, dan vult het buitenland aan: een volle reeks gaat voor.
11. **Noten noemen geen ploeg die het gat kan zijn**, want de noot staat tijdens het spelen in beeld. Gebruik plaatsnummers ("plaats 2 en 3 gelijk op 41 punten"). `Eindstanden.Problems` weigert zo'n noot.
12. **Moeilijkheid herijkt** door `moeilijkheid-inschatter` (05/11): het buitenland staat hoger (vooral Bundesliga en Eredivisie), de recente Belgische top-4-seizoenen lager.

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Eindstand` in `QuestionTypes`, regels in `QuestionRules` (bij voorkeur dezelfde waarden als Het Gat), een DTO met de tabel zonder het antwoord.
- **Server:** een nieuwe vragenbank `eindstand.json` (competitie, seizoen, rijen met plaats, ploeg en punten, `asOf` niet nodig want afgesloten seizoenen). De gatkeuze en de keuzes worden zoals bij Het Gat bij het samenstellen van de reeks bewaard. De clubaliassen uit `HetGat.cs` hergebruiken (eventueel verhuizen naar een gedeelde plek) en uitbreiden met landen.
- **Client:** een klassementstabel op gsm-formaat, de lege rij als invulveld, een animatie die de rij openklapt.
- **Inhoud:** `speler-redacteur` maakt de tabellen met bronnen, `inhoud-controleur` controleert ze. Ruwe schatting: 26 Belgische seizoenen, ±50 buitenlandse (5 competities × 10 seizoenen), ±10 eindrondegroepen en 11 kwalificatiegroepen van België. Dat geeft zo'n 500 mogelijke vragen.
- **Tests:** gatkeuze (nooit twee uit dezelfde tabel in één reeks), afleiders nooit zichtbaar in de tabel, beoordeling met aliassen, daglimiet.

## Notities

- Oorspronkelijk idee was "raad het seizoen aan de stand" (scoring zoals Raad het jaar). De eigenaar koos voor een ploeg invullen.
- 2026-11-04 gebouwd (nog niet gecommit): `QuestionType.Eindstand`, `Eindstanden.cs` (gaten, keuzes, namen, controles), `EindstandTabel.razor`, een JSON-editor in het admin-paneel, `EindstandTests`. Geen migratie: gat en keuzes gaan in de bestaande kolommen `Blanks` en `Choices`.
  - Spelregels zoals Het Gat: 30 seconden, 100 → 50, −5 per foute ploeg, de helft met de keuzes. Lokkers staan per tabel in de JSON (`decoys`).
  - Eerste inhoud: 7 tabellen (5 eindrondegroepen en 1 kwalificatiegroep van België, nagekeken en goedgekeurd; Premier League 2016-17 nog te keuren). Nog geen Belgische competitie: die moet `speler-redacteur` met bronnen maken (2000-01 t/m 2025-26).
  - Na de spelregelreview: een tabel in een reeks houdt haar ploegen en hun volgorde (seeder en admin weigeren een wijziging; punten, lokkers en noot mogen wel), enkel goedgekeurde tabellen spelen, en een lokker die als een ploeg uit de tabel telt ("Ierland" bij Noord-Ierland) is nooit een keuze.
