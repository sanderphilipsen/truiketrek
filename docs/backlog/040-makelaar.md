# 040 – De Makelaar: deadline day aan de telefoon

- **Soort:** feature
- **Status:** bezig
- **Prioriteit:** midden
- **Moeite:** M
- **Aangemaakt:** 2026-10-28
- **Bron:** brainstorm "out of the box"-ronden (2026-10-28)

## Waarom

Alle vraagtypes vragen nu: "wie is dit?" of "wat klopt?". De Makelaar draait dat om: je krijgt een **profiel** en moet zelf de speler vinden die erin past. Zo gebruik je je kennis actief, zoals een sportief directeur dat doet. Het thema is meteen herkenbaar (de transferticker op deadline day, het telefoontje om 23:58) en geeft spanning zonder dat de vragen moeilijker hoeven te worden.

De slimme laag: je **portefeuille slinkt**. Elke speler kan maar één keer verkocht worden, dus de laatste telefoontjes worden ook een logische puzzel ("wie heb ik nog over?"). Wie bij het eerste telefoontje de verkeerde speler verkoopt, komt later in de problemen. Daar praten spelers over.

## Wat

- Je bent makelaar. Op het scherm staat je **portefeuille met 8 spelerskaarten**: naam en vlag, geen statistieken.
- Er komen **5 telefoontjes**, een voor een. Elk telefoontje is een club met **2 of 3 eisen**, bv.:
  > 📞 **Galatasaray:** "We zoeken een kleine aanvaller die al in de Serie A speelde."
- De speler **tikt een kaart aan** (of sleept ze naar de telefoon) om de deal te sluiten. De kaart verdwijnt uit de portefeuille.
- Juist: "Deal rond! ✍️" en de kaart vliegt naar het clublogo (in de clubkleuren getekend, geen echt logo). Fout: "De medische keuring is mislukt", de juiste speler verschijnt kort en het telefoontje is voorbij.
- Over de hele ronde loopt een **klok van 23:58:30 tot 23:59:59** (90 seconden). Wat om middernacht nog niet verkocht is, telt niet.
- Er zijn **3 lokkers** in de portefeuille: spelers die aan 2 van de 3 eisen voldoen. Dat bepaalt de moeilijkheid.
- Eindscherm: "Jouw deadline day", met de 5 deals, je **commissie** (de punten) en de spelers die je bleef zitten.

### Voorbeeldronde (feiten nog te controleren)

Portefeuille: Vertonghen, Alderweireld, Hazard, Lukaku, Mertens, Courtois, Fellaini, Witsel.

| Telefoontje | Eisen | Antwoord | Lokker |
|---|---|---|---|
| Galatasaray | kleine aanvaller, speelde in de Serie A | Mertens | Lukaku (Serie A, niet klein) |
| Everton | spits, ervaring in de Premier League | Lukaku | Hazard (Premier League, geen spits) |
| Real Madrid | keeper | Courtois | – (opwarmer) |
| Shanghai | middenvelder, speelde in China, groter dan 1,90 m | Fellaini | Witsel (China, 1,86 m) |
| Benfica | centrale verdediger, Ajax en Tottenham, speelde in Portugal | Vertonghen | Alderweireld (Ajax en Tottenham, geen Portugal) |

Hazard, Witsel en Alderweireld blijven over.

### Voorstel spelregels

- Punten per juiste deal, plus een **commissiebonus** voor de tijd die nog op de klok staat. Volgens de bestaande schaal in `GameRules`; de getallen laten we doorrekenen door spel-econoom.
- Een fout kost geen punten, maar het telefoontje en de kaart zijn weg (de kaart gaat "naar de verkeerde club").
- Toewijzing op één manier: elk telefoontje heeft precies één juiste speler in de portefeuille en de 5 antwoorden zijn verschillend.
- Server-autoriteit zoals bij de andere types: de client krijgt portefeuille en telefoontjes zonder antwoord, de server beoordeelt elke deal en houdt de klok bij.

## Beslissingen (2026-10-29)

1. **Plaats:** een gewoon vraagtype dat in de daily kan opduiken (één ronde = één vraag), en daarnaast een vaste special op deadline day (1 september en 2 februari).
2. **Fout:** het telefoontje is meteen voorbij en de kaart is weg.
3. **Klok:** één klok van 90 s voor de hele ronde.
4. **Eisen:** gestructureerd op basis van de velden in `fiche.json` waar het kan, plus maximaal één vrije "carrière-eis" per telefoontje. Een test controleert dat elk telefoontje precies één juiste speler heeft.
5. **Hulplijn:** "de scout bellen" (één lokker valt weg) tegen een deel van de punten; het getal bepalen we samen met de rest van de puntentelling.
6. **Naam:** "De Makelaar".

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** type in `QuestionTypes`, puntentelling en klok in `GameRules`, DTO's zonder antwoorden.
- **Server:** `Data/questions/makelaar.json` (portefeuille, telefoontjes, antwoord en lokkers per telefoontje), laden, beoordelen per deal, admin-overzicht.
- **Client:** telefoon-UI met portefeuille en kaarten, de klok, een animatie voor deals (animatie-bouwer), gsm-formaat eerst.
- **Inhoud:** een eerste reeks van een tiental rondes (speler-redacteur), feiten controleren (inhoud-controleur), moeilijkheid inschatten aan de hand van de lokkers.
- **Tests:** unieke toewijzing per ronde, beoordeling, klok, daglimiet; bij gestructureerde eisen een test die elke eis tegen de fiche-data controleert.
- **Later:** een badge "Supermakelaar" (5 op 5 deals) en een online variant waarin twee makelaars dezelfde portefeuille hebben en elkaar deals afsnoepen.

## Notities

- Het idee komt uit een tweede brainstorm, samen met Bluf, Wat weet Vlaanderen? en Geheugenverlies (nog niet in de backlog).
- 2026-10-29 gebouwd (`744445d`). Getallen eerst 30 per deal, commissie tot 50, scout −20, 5 rondes per dag. Daarna: 3 rondes per dag is genoeg, 5 te lang; een ronde is nu 333 waard (60 per deal, commissie tot 33, scout −40), zodat een Makelaar-dag 999 punten is zoals andere dagen.
- Bij het bouwen beslist: een lokker mag het antwoord van een **later** telefoontje zijn (wie hem te vroeg verkoopt, mist hem later); de scout laat zo iemand nooit wegvallen. Een makelaarsronde speelt enkel als ze goedgekeurd is.
- De eerste 5 rondes gebruiken enkel eisen met een veld van de spelersfiche, zodat `MakelaarTests` ze volledig controleert. Een Makelaar-ronde en een spelersfiche over dezelfde speler komen liefst niet in dezelfde reeks (of online naast de daily): `QuestionEngine.SpoilerNames`.
- 2026-10-29: 10 rondes erbij (samen 15), gebouwd uit de spelersfiches met een script dat per telefoontje nagaat dat precies één speler past: Eredivisie, Ligue 1, Spanje, Serie A, Bundesliga, wereldvoetbal, Club Brugge, Anderlecht, Rode Duivels 2002, Premier League. Genoeg voor vijf volle Makelaar-dagen; voor een vaste plaats in de weekplanning zijn er later nog meer nodig.
- Nog open: een online partijtje met De Makelaar testen met twee spelers.
