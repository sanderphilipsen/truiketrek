# 009 – Vraagtype "Raster" (3×3)

- **Soort:** feature
- **Status:** klaar (open vragen afgestemd op 2026-11-05)
- **Prioriteit:** midden
- **Moeite:** L
- **Aangemaakt:** 2026-10-22
- **Bron:** brainstormgesprek over nieuwe vraagtypes; concept afgestemd met de eigenaar op 2026-10-23

## Waarom

Een open vraag met veel juiste antwoorden: kennis en creativiteit tellen, niet alleen herkennen. Met een bonus voor zeldzame antwoorden wordt het een sterke trekker ("niemand anders dacht aan hem!").

## Wat

Een raster van 3×3. Boven de kolommen en naast de rijen staan **clubs** (bv. Anderlecht, Club Brugge, Ajax × Standard, Gent, Chelsea). Per vakje typt de speler een speler die voor beide clubs gespeeld heeft. Hij vult het hele raster in en dient het in één keer in. Pas dan volgt de controle, vakje per vakje.

### Beslissingen (2026-11-05)

- **Een eigen dag:** de rasterdag is de hele daily, zoals Kaartdag en Lijstdag (`Alone: true`).
- **Punten:** elk juist vakje levert 1000 / 9 = **111** punten op (samen 999). Er is **geen zeldzaamheidsbonus**. Dat vervangt de bonus van 2026-10-23.
- **Tijd:** **3 minuten** voor het hele raster. Je vult in, in eender welke volgorde, en mag een vakje leeg laten. Er is **geen controle tijdens het invullen**: pas na het indienen (of als de tijd om is) controleert de server alles. Je kan je antwoorden aanpassen tot je indient. Er zijn dus geen levens en geen tweede kansen.
- **Invoer:** vrij typen, net als bij Wie ben ik?. `AnswerMatcher` herkent schrijfwijzen en achternamen. Bij twee spelers met dezelfde naam is het antwoord juist als een van hen past.
- **Na het indienen kleurt elk vakje groen, rood of grijs** (zie "Controle met drie kleuren" hieronder). Grijs betekent dat de admin het moet nakijken. Na goedkeuring komen de punten erbij, met een melding aan de speler.
- **Samenstellen: volledig automatisch.** De server stelt de rasters zelf samen uit een clubpool:
  - Elk vakje heeft minstens N geldige spelers in Wikidata (voorstel N = 5).
  - Een raster wordt een week op voorhand gemaakt en met zijn lijsten opgeslagen. Zo hangt de daily nooit af van een Wikidata-storing.
  - De admin kan een raster bekijken en vervangen, maar dat hoeft niet.
- **Clubs:** Belgische clubs (huidige en gewezen eersteklassers) **en grote Europese clubs** (bv. Ajax, PSV, Lille, Chelsea, Real Madrid, Bayern) door elkaar. De pool staat in een lijst met Wikidata-ID's. De generator mengt bv. minstens 3 Belgische clubs per raster, om de Vlaamse toets te houden (voorstel).
- **Enkel herenploegen** en **enkel Wikidata als tweede mening** (zie [064](064-wikidata-bron.md)).
- **[010 Verbindingsman](010-vraagtype-verbindingsman.md)** is samengevoegd met dit item.

### Controle met drie kleuren (beslist 2026-11-05)

Na het indienen draaien de vakjes één voor één om (dat geeft de server ook een paar seconden voor opzoekingen):

| Kleur | Wanneer | Punten |
|---|---|---|
| 🟩 **Groen** | De naam staat in de lijst van dat vakje. Die lijst is uit Wikidata gehaald toen het raster gemaakt werd, aangevuld met wat de admin eerder goedkeurde. | 111, meteen |
| 🟥 **Rood** | Leeg vakje. Of de naam is geen voetballer in Wikidata. Of het is een voetballer met een **goed gedocumenteerde** carrière (bv. minstens 3 clubs met jaartallen) waarin minstens een van de twee clubs ontbreekt. | 0 |
| ⬜ **Grijs** | Niet zeker. De naam staat niet in Wikidata of past op meerdere spelers die niet passen. Of de carrière in Wikidata is mager. Of Wikidata reageert niet binnen ±3 s. Het antwoord gaat naar de wachtrij van de admin, met de gevonden Wikidata-gegevens erbij. | 0, of 111 na goedkeuring |

Details:
- **Hoe de server het weet zonder alles live op te vragen:**
  - Bij het maken van het raster haalt de server niet alleen de spelers per vakje op, maar **alle spelers van de 6 clubs, met hun volledige clubgeschiedenis**. Dat zijn een paar honderd tot een paar duizend spelers.
  - Een naam die daar in staat, wordt zonder externe aanroep groen of rood.
  - Alleen een naam die nergens bij de 6 clubs voorkomt, wordt **live** opgezocht in Wikidata. Dat gebeurt één keer, bij het indienen, en het resultaat wordt bewaard. Zo'n naam kan alleen rood (een voetballer die nooit voor die clubs speelde) of grijs worden.
- **Meerdere spelers met dezelfde naam** (bv. "Hazard"): groen als een van hen past. Rood alleen als ze allemaal duidelijk niet passen. Anders grijs.
- **Groen komt alleen uit de lijst die op voorhand vastgelegd werd.** Wie vandaag Wikidata aanpast om zijn eigen antwoord juist te maken, haalt hoogstens een grijs vakje, en dan beslist de admin.
- **Rood is niet onfeilbaar:** Wikidata kan een uitleenbeurt missen. Een speler die vindt dat hij gelijk heeft, kan het vakje betwisten via [032](032-vraag-betwisten.md). Dan gaat het als grijs naar de admin.
- **Goedkeuring of afkeuring door de admin** geldt voor iedereen die dezelfde speler in dat vakje gaf, ook op latere rasters met hetzelfde clubpaar. Een afgekeurd grijs vakje wordt rood.

### Beslissingen (2026-10-23, deels vervangen)

- **Enkel club × club.** Geen landen, competities of vrije categorieën ("Rode Duivel", "trainer geworden"): die zijn moeilijker te controleren.
- **Eén raster per dag, hetzelfde voor iedereen.** Nodig voor de zeldzaamheidsbonus en leuk om te vergelijken.
- **Een speler mag maar één keer in het raster.**
- **Controle in drie lagen**, zodat we niet alle clubgeschiedenissen zelf moeten invoeren:
  1. **Vooraf:** bij het samenstellen van het raster haalt de server per vakje de lijst geldige spelers uit **Wikidata** (`P54` "speelde voor" beide clubs, `P106` = voetballer) en slaat die op. Vakjes met te weinig spelers vallen af. Bij het indienen is de controle een opzoeking in die lijst met `AnswerMatcher` voor schrijfwijzen. Er zijn geen externe aanroepen tijdens het spelen.
  2. **Antwoord niet in de lijst:** niet meteen fout, maar **voorlopig ⏳**. Een achtergrondtaak zoekt de speler op naam op in Wikidata en zet zijn gekende clubs (met jaren en een link) bij het antwoord. ~~Claude Haiku om advies~~: geschrapt op 2026-11-05, enkel Wikidata (zie [064](064-wikidata-bron.md)).
  3. **De admin beslist** in het admin-paneel, met de Wikidata-gegevens erbij. Een goedgekeurde speler komt blijvend in de lijst van dat clubpaar.
- **Score:** antwoorden uit de lijst tellen meteen. Een ⏳-antwoord wordt na goedkeuring **later bijgeteld**, met een melding aan de speler (via de nieuwe meldingen).

### Test met Wikidata (2026-10-23)

| Vakje | Gevonden | Voorbeelden |
|---|---|---|
| Anderlecht × Club Brugge | 32 | Staelens, Rensenbrink, Degryse, Verheyen, Odoi |
| Genk × Nederlander | 6 | Bizot, Engelaar, Boëtius |

Het werkt, maar Wikidata is **onvollediger dan de werkelijkheid**: Anderlecht × Brugge heeft in het echt veel meer spelers. Daarom is laag 2 en 3 nodig, en daarom moet elk raster vooraf gecontroleerd worden op genoeg antwoorden per vakje.

## Open vragen

- **⏳ na middernacht:** tegen wanneer moet de admin ⏳-antwoorden behandeld hebben, en worden de dagwinnaar en de klassementen daarna herberekend? Voorstel: geen deadline. Een goedkeuring telt altijd bij, net zoals een [correctie](031-correctie-gespeelde-dag.md). De dagwinnaar wordt herberekend tot de volgende middag, daarna ligt hij vast. Uitwerken samen met 031.
- **Minimum N geldige spelers per vakje:** 5 is het voorstel. Na de eerste gegenereerde rasters bijsturen.

## Aanpak (optioneel)

- **Data:** een clubpool (naam, aliassen, Wikidata-ID, land). Nieuwe tabellen voor het raster van de dag en de geldige spelers per clubpaar (naam, Wikidata-ID, bron: `wikidata` of `admin`). Plus een tabel voor ⏳-antwoorden met de gevonden Wikidata-gegevens. Migratie via de skill `ef-migratie`.
- **Server:** de gedeelde `WikidataClient` uit [064](064-wikidata-bron.md), gebruikt door een generator die een week vooruit rasters maakt, niet tijdens het spelen. Een achtergrondtaak voor ⏳-antwoorden.
- **Shared:** nieuw `QuestionType` (bv. `Raster`), regels in `QuestionRules`.
- **Client:** raster van 3×3 op 375 px, invoer per vakje, ⏳-status, en na de dag de zeldzaamheid per vakje ("12% koos ook Staelens").
- **Server-autoriteit:** de client krijgt nooit de lijst geldige spelers.
- Volg de skill `nieuw-vraagtype`; laten nakijken door `spelregel-reviewer` (punten, daglimiet, punten achteraf) en `security-wachter` (externe aanroep, admin).

## Notities

- 2026-11-05: het Raster wordt de eerste toepassing van de gedeelde Wikidata-dienst ([064](064-wikidata-bron.md)). Beslist: enkel Wikidata als tweede mening (geen Haiku), `WikidataId` op spelers en clubs, enkel herenploegen. Let op: omdat de lijst van een vakje zelf uit Wikidata komt, vindt een tweede opzoeking zelden iets nieuws. Ze helpt vooral als Wikidata intussen aangevuld werd, of als de schrijfwijze anders is. Een echt gat (zoals Refaelov bij Anderlecht × Club Brugge) moet de admin met de hand oplossen.
- 2026-10-23: de voorwaarde "clubgeschiedenis per speler in `Player`" vervalt. De controle loopt via Wikidata en de admin, niet via de eigen spelersdatabase.
