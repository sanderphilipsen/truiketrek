# 043 – Vraagtype "Het Gat" (werktitel: Het Tussenstation)

- **Soort:** feature
- **Status:** bezig
- **Prioriteit:** midden
- **Moeite:** S–M (S met meerkeuze, M als de speler de club intypt)
- **Aangemaakt:** 2026-10-29
- **Bron:** brainstorm nieuwe speltypes (2026-10-29)

## Waarom

Carrièrepad vraagt "wie is de speler?". Het Tussenstation draait dat om: je **kent** de speler, maar je moet weten **waar** hij tussendoor speelde. Dat is een andere soort kennis. Iedereen kent Lukaku, maar wie weet nog waar hij tussen Chelsea en Manchester United zat? Precies daar zit het "ah ja, natuurlijk!"-moment.

Het type kost bijna geen nieuwe inhoud. Het draait op de **454 bestaande carrièrepaden** in `carriere.json`, waarvan er 452 goedgekeurd zijn. Eén pad kan zelfs meerdere vragen geven, met telkens een ander gat.

## Wat

- Je ziet de **naam van de speler** en zijn carrière als een metrolijn: stations van boven naar beneden, met de jaren erbij.
- Eén station is leeg: **"? (2013–2017)"**.
- Je vult de ontbrekende club in. Bij een juist antwoord rijdt het treintje door naar het volgende station. Bij een fout antwoord verschijnt de juiste club.

### Voorbeeld

> **Romelu Lukaku**
> Anderlecht (2009–2011) → Chelsea (2011–2014) → **? (2013–2017)** → Manchester United (2017–2019) → Inter → …
>
> Antwoord: **Everton**

### Voorstel spelregels

- **100 punten** per vraag, 10 per dag, zoals Carrièrepad.
- **Hulplijn:** na x seconden of op vraag van de speler verschijnt een tip, die punten kost:
  1. het land of de competitie van de club,
  2. de eerste letter.
- **Welk station mag leeg?** De server kiest het gat met vaste regels:
  - nooit de **eerste of de laatste** club (die zijn te bekend of te recent),
  - geen club die **twee keer** in het pad staat (Chelsea bij Lukaku), want dan is het gat te makkelijk,
  - liefst geen **huurbeurt** (277 regels met "huur"), tenzij het pad weinig clubs heeft,
  - het pad moet minstens **4 clubs** hebben (32 paden hebben er maar 3).
- **Spoiler:** een Tussenstation en een Carrièrepad over dezelfde speler komen niet in dezelfde dag (`QuestionEngine.SpoilerNames`, zoals bij De Makelaar).
- Server-autoriteit zoals altijd: de client krijgt het pad zonder de ontbrekende club, de server beoordeelt.

## Open vragen

1. **Intypen of kiezen?** Dit is de grootste keuze.
   - *Intypen* is moeilijker en voelt als echte kennis, maar clubnamen zijn lastig te beoordelen: 749 verschillende clubs in de data, en schrijfwijzen als "Inter" en "Internazionale", "Spurs" en "Tottenham Hotspur", "Zenit" en "Zenit Sint-Petersburg". Daar is een aliaslijst voor clubs nodig.
   - *Vier keuzes* is meteen bouwbaar en snel te spelen op gsm. De afleiders komen uit dezelfde periode en hetzelfde niveau (bv. andere clubs uit de Premier League).
   - **Voorstel:** intypen, met een hulplijn "toon 4 keuzes" voor de helft van de punten. Dan hebben we wel de aliaslijst nodig. Wordt het te groot, dan starten we met enkel meerkeuze.
2. **Jaren tonen?** Met de jaren erbij is het gat beter te plaatsen, maar de overlap bij huurbeurten (Chelsea 2011–2014 en Everton 2013–2017) kan verwarren. Voorstel: jaren tonen, en huurbeurten als zijtak tekenen.
3. **Moeilijkheid:** die hangt af van het gat, niet van de speler (Everton bij Lukaku is makkelijk, AGOVV bij Mertens niet). Kiezen we het gat automatisch volgens hoe vaak de club in de data voorkomt, of zetten we per pad een vast gat in de JSON (meer werk, wel controleerbaar)?
4. **Eén of twee gaten?** Een variant met twee gaten voor 200 punten, zoals Opstelling, kan later.
5. **Naam:** "Het Tussenstation" of iets anders ("De Overstap", "Waar was hij?")?

## Beslissingen (2026-10-29)

1. **Intypen, met hulplijn:** de speler typt de club in. De hulplijn "toon 4 keuzes" kost de helft van de punten. Daarvoor komt er een aliaslijst voor clubs.
2. **Jaren:** elk station krijgt zijn jaren. Huurbeurten worden als zijtak getekend.
3. **Gatkeuze:** automatisch door de server, per dag, volgens de regels hierboven. De moeilijkheid volgt uit hoe vaak de club in de data voorkomt. Een optioneel veld in de JSON kan een vast gat opleggen.
4. **Naam:** "Het Gat" (`QuestionType.Gat`).

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Tussenstation` in `QuestionTypes`, punten en hulplijn in `GameRules`, en een DTO met het pad zonder het antwoord.
- **Server:** geen nieuwe vragenbank. Het type leest `carriere.json` (zoals `FromPlayers` de spelers leest). De gatkeuze is deterministisch per dag, zodat iedereen hetzelfde gat krijgt. Daarnaast komt er een aliaslijst voor clubs als we kiezen voor intypen, en een spoilerregel met Carrièrepad.
- **Client:** de metrolijn op gsm-formaat, met een animatie bij het juiste antwoord (animatie-bouwer).
- **Admin:** het overzicht toont per pad welk gat gekozen zou worden.
- **Tests:** de regels voor de gatkeuze (niet eerste of laatste, geen dubbele club, minimumlengte), beoordeling met aliassen, de spoilerregel en de daglimiet.

## Notities

- Ideeën uit dezelfde brainstorm, nog niet in de backlog: Eindstand, De VAR (twee waarheden, één leugen), Naamketting, Flitsfoto, Penaltyreeks en De Zaterdagpuzzel.
- 2026-10-29 gebouwd (nog niet gecommit). Wat afwijkt van het concept:
  - Geen tips (land, eerste letter): enkel de hulplijn met 4 keuzes. 30 seconden, 100 → 50 punten (sneller = meer), −5 per foute club, de helft met de keuzes. Na de keuzes is een foute keuze meteen het einde, anders tik je alle vier aan.
  - Het gat staat niet in de JSON: de picker kiest het bij het samenstellen van de reeks (voorrang voor een club die in minstens 3 paden staat) en bewaart het in `Blanks`, de keuzes in een nieuwe kolom `Choices` (migratie `HetGatKeuzes`). Een vast gat in de JSON kan later nog.
  - Huurbeurten zijn nooit een gat. Een gat en een carrièrepad over dezelfde speler komen liefst niet samen in een reeks (`SpoilerNames`).
  - Clubnamen: voorvoegsels vallen weg ("KRC Genk" = "Genk"), een aliaslijst in `HetGat.cs`, en één opvallend woord ("AGOVV", "Hamburger"), maar nooit een woord dat bij meerdere clubs hoort ("Brugge", "Madrid", "Inter").
  - Getest op 375 px in de daily: typen, de keuzes, een huurbeurt als zijtak, juist en fout. Online is enkel met de tests gecontroleerd, nog niet met twee spelers in de browser.
