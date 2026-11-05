# 048 – Vraagtype "Koppelen": trek de juiste lijnen

- **Soort:** feature
- **Status:** bezig (gebouwd 2026-11-05, nog niet gecommit)
- **Prioriteit:** midden
- **Moeite:** M (bouw M; inhoud S voor de eerste drie thema's, die bestaande data hergebruiken)
- **Aangemaakt:** 2026-11-04
- **Bron:** brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

Elk bestaand type vraagt één antwoord. Koppelen vraagt vijf kleine beslissingen die samen één puzzel vormen: als je er drie zeker weet, volgen de andere twee door eliminatie. Dat geeft een ander ritme, en het voelt op een gsm goed aan (tikken in plaats van typen).

Er bestaat al veel inhoud die we kunnen hergebruiken: rugnummers, carrièrepaden, spelersfiches en stadions.

## Wat de speler ziet

- Bovenaan staat de opdracht ("Welk rugnummer droeg hij?") met het thema als klein label ("Rugnummers").
- Links staan **5 kaartjes** (bv. spelers), rechts **5 kaartjes** (bv. nummers) in een andere volgorde.
- Je **tikt links en dan rechts** (of eerst rechts en dan links). Er verschijnt een lijn en beide kaartjes krijgen dezelfde kleur. Tik je op een gekoppeld kaartje, dan gaat die koppeling los.
- **Zijn er 4 gekoppeld, dan legt de app de laatste koppeling zelf.** Er blijft maar één mogelijkheid over, en zo moet de speler niet tikken voor iets wat al vastligt. Hij kan die koppeling nog losmaken.
- Is alles gekoppeld, dan tik je op **Bevestig**. Loopt de tijd af, dan stuurt de app door wat er ligt (zoals bij Op volgorde, `VolgordeAutoSendSeconds`). Losse kaartjes tellen als fout.
- **Onthulling:** de juiste lijnen kleuren groen. De foute worden rood gestippeld, met de juiste lijn in het groen ernaast. Onder de vraag staat "3 van 5 juist · 54 punten".

### Schets (375 px)

```
 Rugnummers                      ⏱ 38
 Welk rugnummer droeg hij?

 ┌────────────────┐        ┌──────┐
 │ C. Ronaldo     │────────│  10  │
 │ Man. United    │        └──────┘
 └────────────────┘        ┌──────┐
 ┌────────────────┐    ┌───│   7  │
 │ L. Messi       │────┘   └──────┘
 │ Barcelona      │        ┌──────┐
 └────────────────┘        │  17  │
        …                  └──────┘
            [  Bevestig  ]
```

De linkerkolom is breed (naam + klein regeltje met de context), de rechterkolom smal: een nummer, een jaar of een korte club. Zo passen 5 rijen met tikvlakken van minstens 44 px op een scherm van 375 × 667 zonder te scrollen.

## Spelregels (voorstel)

| Regel | Voorstel | Bestaande regel of reden |
|---|---|---|
| Paren per vraag | **5** | Past op 375 px; 6 moet scrollen |
| Tijd | **45 s** voor de hele vraag | Meer werk dan Snelvuur (20 s), minder dan Op volgorde (60 s) |
| Punten | **20 per juiste koppeling × snelheidsfactor** (`SpeedPoints`: 100 % → 50 % over 45 s) | Zoals De Weegschaal: deelpunten, maar snelheid telt mee |
| Deelpunten | Ja, toevoegen aan `PartialScores` | "3 van 5" is deels juist, niet fout |
| Fout antwoord | Geen strafpunten | Een foute lijn kost al de 20 punten van dat paar |
| Hulplijn "toon keuzes" | **Geen** | Het type is al meerkeuze |
| Per dag | Hoogstens 2 in de daily (`PerDay`), 100 punten per vraag | Het is een puzzel; tien op een dag is te veel van hetzelfde |
| Uit één thema | Hoogstens 1 vraag per dag | Anders zie je dezelfde namen twee keer |

**Waarom geen alles-of-niets?** Met 5 paren zijn er maar 5 mogelijke uitkomsten: 0, 1, 2, 3 of 5 juist (4 juist kan niet: dan ligt de vijfde ook juist). Deelpunten volgen dat vanzelf: 0, 20, 40, 60 of 100. Bij alles-of-niets is één verwisseling (= 2 fouten) meteen 0, en dat voelt te hard voor een speler die 3 van de 5 wist.

## Waar komen de vragen vandaan: thema's met een pool

Hetzelfde patroon als De Weegschaal: een **vragenbank met thema's** (`koppelen.json`). Elk thema heeft een **pool van minstens 10 paren**. De server trekt er bij het samenstellen 5 uit. Zo heb je de controle van vaste inhoud (alles nagekeken, met bronnen) en toch veel verschillende vragen.

**De bestaande data hergebruiken we bij het schrijven, niet bij het spelen.** Een script of `speler-redacteur` haalt kandidaten uit `rugnummer.json`, `carriere.json` en `fiche.json`, maar de paren komen in `koppelen.json` te staan en gaan langs `inhoud-controleur`. Een runtime-afleiding ("eerste club in het carrièrepad") is te vaak dubbelzinnig: een jeugdclub, een uitleenbeurt of een korte passage.

### Eerste thema's

| # | Thema | Links ↔ rechts | Bron | Voorraad |
|---|---|---|---|---|
| 1 | **Rugnummers** | Speler (+ club) ↔ rugnummer | `rugnummer.json` (52 goedgekeurd) | Klaar om over te nemen |
| 2 | **Doorbraak** | Speler ↔ club waar hij doorbrak | `carriere.json` (452 spelers), kiezen met de hand | ±40 paren selecteren |
| 3 | **Rode Duivels in cijfers** | Speler ↔ aantal interlands | `fiche.json` / `weegschaal.json` | ±20 paren, actualiseren met `asOf` |
| 4 | **Gouden Schoen** | Winnaar ↔ jaar | Nieuw, ±70 winnaars sinds 1954 | Kleine lijst via `speler-redacteur` |
| 5 | **Bijnamen** | Club of speler ↔ bijnaam | Wacht op [046](046-vraagtype-bijnaam.md) en de bijnamen uit [050](050-vraagtype-groepschat.md) | Later |
| 6 | **Trainers** | Trainer ↔ titel (club + seizoen) | Nieuw | Later |

**Club ↔ stadion laten we voorlopig weg:** dat is precies deel 2 van de Kaartdag ([008](008-vraagtype-kaart.md), op de branch `kaartdag`). Kiezen we het toch, dan nooit op dezelfde dag als een kaartdag.

### Regels voor een set (controleert de server bij het trekken)

- **Eén oplossing:** in de 5 getrokken paren komt elk item links en elk item rechts maar één keer voor. Bij Rugnummers hebben 8 spelers nummer 10, dus de server trekt hoogstens één nummer 10 per set. Bij Gouden Schoen staat een speler die vaker won hoogstens één keer in de set.
- **Geen weggever:** het rechterkaartje bevat geen woord uit het linkerkaartje (een stad of clubnaam in de naam van een stadion, een spelersnaam in een bijnaam).
- **Moeilijkheid:** elk paar heeft een eigen `difficulty`. De moeilijkheid van de set is het gemiddelde, en de picker zoekt een set die past bij de dag (zoals bij de andere types). Een thema mag gerust makkelijke en moeilijke paren mengen: de makkelijke helpen de moeilijke door eliminatie.
- **Variatie in de getallen** (thema 1, 3, 4): niet vijf jaartallen binnen 3 jaar, anders wordt het gokken. Regel: twee waarden in een set liggen minstens `KoppelenMinGap` uit elkaar (2 bij nummers, 3 bij jaren, 5 bij interlands).

### Data (`koppelen.json`)

```json
{
  "theme": "Rugnummers",
  "question": "Welk rugnummer droeg hij?",
  "leftLabel": "Speler",
  "rightLabel": "Rugnummer",
  "numeric": true,
  "pairs": [
    { "left": "Cristiano Ronaldo", "sub": "Manchester United", "right": "7", "difficulty": 1 },
    { "left": "Lionel Messi", "sub": "FC Barcelona", "right": "10", "difficulty": 1 },
    { "left": "Kevin De Bruyne", "sub": "Manchester City", "right": "17", "difficulty": 1 }
  ],
  "status": "review",
  "asOf": null,
  "sources": ["…"],
  "tags": ["rugnummers"],
  "checkedAt": "2026-11-05"
}
```

- `pairs`: minstens 10 (de seeder weigert minder), anders komen dezelfde paren steeds terug.
- `sub`: optioneel, een klein regeltje onder het linkerkaartje (club, periode) om dubbelzinnigheid weg te nemen.
- `numeric`: aan voor getallen, dan geldt `KoppelenMinGap` en sorteert de rechterkolom van klein naar groot in plaats van willekeurig. Zo verraadt de volgorde niets en zoekt de speler sneller.
- `asOf`: bij tijdgevoelige thema's (interlands), zodat `inhoud-onderhoud` ze meeneemt.

## Server-autoriteit

- De client krijgt de twee kolommen elk met een **eigen willekeurige ID per kaartje** (niet de index in de pool, niet in dezelfde volgorde). De koppeling zelf zit niet in de DTO.
- De client stuurt één antwoord: de lijst met paren (`linksId → rechtsId`). De server beoordeelt, berekent de punten met zijn eigen klok, en stuurt pas dan de juiste koppeling mee in het resultaat.
- Een tweede antwoord op dezelfde vraag doet niets (zoals bij Op volgorde).
- Een paar met een onbekende ID of een ID die twee keer voorkomt, telt als fout. Het hele antwoord wordt niet geweigerd.

## Toegankelijkheid

- Tikken in plaats van slepen: werkt met één vinger, met een schermlezer en met "minder beweging".
- Elk kaartje is een knop. Na een koppeling leest de schermlezer "Cristiano Ronaldo gekoppeld aan 7". Een gekoppeld kaartje heeft ook een nummer of vorm naast de kleur, zodat kleurenblinde spelers de paren nog zien.
- De lijnen zijn decoratie (SVG, `aria-hidden`). De koppeling staat ook in de tekst van de kaartjes.
- Bij "minder beweging" verschijnen de lijnen meteen, zonder dat ze getekend worden.

## Beslissingen (2026-11-05)

Alle voorstellen zijn overgenomen.

| # | Vraag | Beslist |
|---|---|---|
| 1 | Snelheid of niet? | **Ja:** 50 per juist paar × snelheidsfactor (100 % → 50 % over 45 s), zoals De Weegschaal. |
| 2 | Hoeveel per dag? | **Herzien op 2026-11-05: een dag op zich, 4 rondes × 250 = één daily** (solo-type, zoals De Zondag en de Detectivedag; niet in een mix, niet online). Eerst was het "hoogstens 2 in de daily". |
| 3 | Thema's bij de start | **Rugnummers, Doorbraak en Rode Duivels in cijfers.** Gouden Schoen als vierde zodra de lijst er is. |
| 4 | Laatste koppeling automatisch? | **Ja.** De speler kan ze nog losmaken. |
| 5 | Lokker rechts (5 tegen 6)? | **Niet nu.** Eventueel later als moeilijke variant. |
| 6 | Online? | **In fase 2**, zoals De Groepschat. De tegenstander ziet "aan het koppelen…" en daarna het aantal juist. |
| 7 | Specials met een eigen thema? | **Ja**, via `tags` op het thema. |

## Aanpak

Volg de skill `nieuw-vraagtype`.

- **Shared:** `QuestionType.Koppelen`, een `QuestionTypeInfo` (`PerDay` 2, 100 punten, bestand `koppelen`), regels in `QuestionRules` (`KoppelenPairs` = 5, `KoppelenSeconds` = 45, `KoppelenMinPool` = 10, `KoppelenMinGap`, `KoppelenPoints(right, elapsed)`), toevoegen aan `PartialScores`. DTO's: `KoppelenData(Theme, Question, LeftLabel, RightLabel, Left: List<KoppelenCard>, Right: List<KoppelenCard>)` met `KoppelenCard(Id, Text, Sub)`, een antwoord met de paren, en een resultaat met de juiste koppeling.
- **Server:** seeder met validatie (minstens 10 paren, geen dubbele links-items, verplichte velden), picker die 5 paren trekt volgens de setregels (uniek, geen weggever, `MinGap`, moeilijkheid), willekeurige ID's per kaartje, beoordeling per paar, en velden in het admin-paneel (thema met de lijst paren).
- **Client:** twee kolommen met kaartjes, kleur + nummer per koppeling, SVG-lijnen, automatisch de laatste koppeling, Bevestig-knop, auto-verzenden aan het einde, onthulling met groene en rode lijnen (`ux-designer`, `animatie-bouwer`, daarna `mobiel-tester` op 375 px).
- **Inhoud:** `speler-redacteur` zet thema 1–3 om naar `koppelen.json` (met bronnen, minstens 15 paren per thema); `inhoud-controleur` en `moeilijkheid-inschatter` daarna. In de mix zodra er 3 thema's goedgekeurd zijn.
- **Tests:** puntentelling (0/1/2/3/5 juist, met snelheid), een set heeft altijd één oplossing (ook bij dubbele rugnummers), geen weggever, `MinGap`, de DTO verraadt de koppeling niet (ID's, volgorde), dubbele of onbekende ID's, een tweede antwoord, daglimiet. Review door `spelregel-reviewer`.

## Notities

- 2026-11-05: uitgewerkt. Kozen voor thema's met een pool (het patroon van De Weegschaal) in plaats van vaste sets of een afleiding tijdens het spelen. Gemerkt: `rugnummer.json` bevat clubnummers (niet bij de Rode Duivels) en 8 spelers met nummer 10, dus het thema heet "Rugnummers" met de club als regeltje, en de picker bewaakt de uniciteit. Club ↔ stadion overlapt met de Kaartdag (008) en valt voorlopig weg.
- 2026-11-05: afgestemd met de eigenaar: alle voorstellen bij de open vragen overgenomen. Status naar `klaar`.
- 2026-11-05: gebouwd (`Koppelingen.cs`, `KoppelenBord.razor`, `koppelen.json`, `KoppelenTests.cs`). Afwijkingen van het concept:
  - **Geen moeilijkheid per paar.** De picker gebruikt de moeilijkheid van het thema, zoals bij De Weegschaal. Per paar kan later nog.
  - **De afstand tussen getallen staat per thema** in de data (`minGap`), niet als vaste regel. Rugnummers 0 (een nummer is een feit, geen schatting), interlands 5.
  - **Inhoud:** Rugnummers (52 paren uit de goedgekeurde `rugnummer.json`) en Rode Duivels in cijfers (20 paren uit de goedgekeurde maatstaf van `weegschaal.json`) zijn meteen goedgekeurd. Doorbraak (20 paren) staat op `review`: `inhoud-controleur` schrapte Meunier, Defour, Ibrahimović en Doku (twee clubs verdedigbaar), maar opende niet elke bron. Gouden Schoen volgt nog.
- 2026-11-05: op vraag van de eigenaar omgebouwd tot een **dag op zich: 4 rondes × 250** (`Alone`, 50 per paar). Een thema mag 2 rondes van een dag dragen (`KoppelenPerThema`), en de tweede ronde trekt dan andere kaartjes links. Zo is een Koppelen-dag al speelbaar met de 2 goedgekeurde thema's. In de weekplanning te kiezen. Daarmee vallen ook twee reviewpunten weg: een dag met alleen Koppelen gaf maar 200 punten, en een Weegschaal of Rugnummer op dezelfde dag kon een ronde verklappen. Verder uit de review (`spelregel-reviewer`) hersteld:
  - een ongeldige waarde in de gok telt als los kaartje in plaats van het hele antwoord te negeren;
  - de woordlengte voor een weggever staat in Shared (`KoppelenLeakWordLength`);
  - wie "Ik stop" tikt of de app verlaat, stuurt de gelegde lijnen in, zodat de juiste nog tellen;
  - nieuwe tests: een tweede inzending, de tijd om zonder inzending, en 2 thema's die samen een dag vullen.
  De badge "Solist" (elke solodag spelen) vraagt nu één solodag meer.
