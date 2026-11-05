# 064 – Wikidata als bron: importeren, controleren, onderhouden

- **Soort:** techniek
- **Status:** klaar (afgestemd op 2026-11-05)
- **Prioriteit:** midden
- **Moeite:** M (de dienst zelf en het eerste gebruik), daarna S per extra toepassing
- **Aangemaakt:** 2026-11-05
- **Bron:** brainstorm nieuwe vraagtypes (2026-11-05), vraag van de eigenaar: "kan de app API's aanspreken om antwoorden te controleren?"

## Waarom

Verschillende vraagtypes hebben **volledige lijsten** of **gestructureerde feiten** nodig die we nu met de hand schrijven:
- [009 Raster](009-vraagtype-raster.md): wie speelde voor club X en Y?
- De Bankzitter (brainstorm): alle doelmannen van de Rode Duivels, met hun aantal interlands.
- Tussenstand en De Bondsbeambte (brainstorm): data uit matchen en carrières.
- [026 Hoger of lager](026-vraagtype-hoger-of-lager.md): getallen per speler.
- Het onderhoud van alles met een `asOf`.

**Wikidata** is de gestructureerde database achter Wikipedia: gratis, zonder sleutel, met een open licentie (CC0, geen bronvermelding verplicht). Je bevraagt ze met SPARQL. Eén gedeelde dienst maakt al die toepassingen goedkoper.

## Wat is Wikidata, kort

- Elk ding heeft een ID: Club Brugge = `Q190916`, Anderlecht = `Q187528`.
- Feiten zijn eigenschappen:
  - `P54` speelde voor (met start- en einddatum, en soms het aantal wedstrijden en doelpunten);
  - `P1532` speelt voor land;
  - `P569` geboortedatum;
  - `P413` positie;
  - `P106` beroep (voetballer = `Q937857`).
- Je bevraagt ze via `https://query.wikidata.org/sparql`. Het antwoord komt in JSON of CSV, meestal binnen 1 à 2 seconden.

### Test 2026-11-05: wie speelde voor Club Brugge én Anderlecht?

Eén query, 1 seconde, **34 rijen**, waaronder Degryse, Verheyen, Broos, Staelens, Rensenbrink, Vandereycken, Odjidja, Percy Tau, De Vlieger, Tchité, ...

Wat de test leert:
- **Onvolledig:** Lior Refaelov leek te ontbreken. Dat bleek een fout in de query (zie de notitie over `wdt:` en `p:/ps:` onderaan). Met de juiste query staat hij er wel in. Toch zijn er in het echt meer spelers dan Wikidata kent, vooral uit oudere periodes.
- **Fouten:** Heleen Jaques is een speelster van het vrouwenelftal, maar hangt aan de herenclub.
- **Dubbels:** Johan Devrindt staat er twee keer in, met twee geboortejaren. Tom De Sutter ook.

**Conclusie:** Wikidata is een uitstekende **bron om voorstellen te doen en vermoedens te controleren**, maar geen scheidsrechter. Wat erin staat, is waarschijnlijk juist. Wat er niet in staat, is daarom nog niet fout.

## Wat (hoe het in de app past)

Gouden regel: **Wikidata wordt nooit bevraagd tijdens het spelen.** Antwoorden worden altijd gecontroleerd tegen onze eigen, goedgekeurde data in de databank. Zo spelen alle spelers van een dag tegen dezelfde meetlat, en ligt de daily niet stil als Wikidata traag of onbereikbaar is.

Drie toepassingen, in deze volgorde:

### 1. Importeren in het admin-paneel (voorstellen)
- Nieuw scherm "Uit Wikidata" in het admin-paneel. De admin kiest een **sjabloon**:
  - speelde voor club X én Y;
  - Rode Duivels per positie, met interlands;
  - selectie van toernooi Z;
  - spelers geboren in gemeente W.
- De admin vult de parameters in (clubs gekozen via zoeken, niet via een ID intypen).
- De server voert de query uit en toont een **voorbeeld**: elke naam met geboortejaar, link naar Wikidata en een waarschuwing bij dubbels of twijfels (bv. een vrouwenploeg, geen geboortedatum).
- De admin vinkt aan, vult aan met wat ontbreekt (Refaelov) en bewaart. Er ontstaat een `QuizItem` met status **`review`**, met `Sources` = de Wikidata-URL en `AsOf` = vandaag. Daarna loopt de gewone workflow: de inhoud-controleur kijkt het na en de admin keurt goed.

### 2. Tweede mening bij een "fout" antwoord (voor open vragen met een lijst)
- Een speler typt een naam die niet in onze lijst staat. Hij krijgt meteen het normale "fout" (of ⏳, zoals voorgesteld bij 009).
- Een **achtergrondtaak** zoekt de naam op in Wikidata. Lijkt het antwoord toch juist (bv. hij speelde echt voor beide clubs), dan komt het in een wachtrij **"mogelijk juist"** in het admin-paneel.
- De admin keurt goed. De naam gaat in de lijst, en wie hem gaf, krijgt via [031 Correctie](031-correctie-gespeelde-dag.md) zijn punten alsnog.
- Zo verdwijnt het grootste risico van De Bankzitter en het Raster: een obscure maar juiste naam die als fout geteld wordt.

### 3. Onderhoud (verouderde feiten signaleren)
- Een knop of een geplande taak vergelijkt het aantal interlands, de huidige club en ander tijdgevoelig materiaal van spelers met een `WikidataId` met wat wij hebben.
- Dat geeft een lijst "verschilt van Wikidata" als werklijst voor de agent `inhoud-onderhoud`. Er wordt nooit automatisch overschreven.

## Aanpak

- **Server:** een `WikidataClient` met:
  - `AddHttpClient`, een vaste generieke `User-Agent` (bv. `TruitjeTrek/1.0`, zonder persoonlijk e-mailadres) en een timeout van ±10 s;
  - caching per query (een dag);
  - een paar vaste, geteste querysjablonen in code, nooit vrije SPARQL vanuit de browser.
- Alleen admin-endpoints en achtergrondtaken gebruiken de dienst. De client (Blazor) praat nooit rechtstreeks met Wikidata.
- **Data:**
  - Een veld `WikidataId` (bv. `Q559311`) op spelers en clubs. Namen zijn dubbelzinnig, ID's niet, en het maakt toepassingen 2 en 3 betrouwbaar.
  - Een tabel voor de wachtrij "mogelijk juist".
  - Migratie via de skill `ef-migratie`.
- **Tests:** de querysjablonen testen tegen opgenomen JSON-antwoorden (geen live aanroepen in de tests). Daarbij ook het opruimen van dubbels en het filteren van vrouwenploegen.
- **Raakt:** 009 Raster (laag 1 en 2 daar = toepassing 1 en 2 hier), 031 en 032, en de nieuwe vraagtypes uit de brainstorm.

## Beslissingen (2026-11-05)

1. **Eerste toepassing: het [Raster](009-vraagtype-raster.md).** Dat gebruikt toepassing 1 (de lijst geldige spelers per clubpaar vooraf ophalen) en toepassing 2 (een antwoord dat niet in de lijst staat, laten nakijken). De algemene import in het admin-paneel komt daarna en hergebruikt dezelfde dienst.
2. **`WikidataId` op alle spelers, half automatisch.** De server stelt eenmalig per speler een ID voor op basis van naam en geboortedatum. De admin bevestigt in het admin-paneel. Nieuwe spelers via een import krijgen het ID meteen.
3. **De tweede mening is enkel Wikidata, geen AI.** Er is geen Claude Haiku, dus geen API-sleutel, geen kosten per controle en geen risico op prompt-injectie. De admin beslist altijd.
4. **Enkel heren.** De sjablonen filteren spelers van vrouwenploegen eruit (en tonen ze als waarschuwing in het voorbeeld).

## Open vragen

- **Mag de speler bij een ⏳-antwoord zien dat het nagekeken wordt?** Wordt beslist bij 009.

## Notities

- 2026-11-05, belangrijke technische les: gebruik in queries **`p:P54/ps:P54`** en niet `wdt:P54`. `wdt:` geeft alleen de statements met de "beste rang" terug. Is één club van een speler als "preferred" gemarkeerd (vaak zijn huidige club), dan verdwijnen al zijn andere clubs uit de query. Zo leek Refaelov te ontbreken bij Club Brugge × Anderlecht. Met `p:P54/ps:P54` staat hij er wel in.

- 2026-11-05: live test met de query hierboven (Club Brugge × Anderlecht) gaf 34 rijen in ±1 s. Daarin één fout (vrouwenploeg), twee dubbels en minstens één ontbrekende speler.
