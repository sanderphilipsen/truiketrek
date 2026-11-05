# 👕 Truitje Trek – Voetbalquiz

Een mobiele quiz-app (Blazor WebAssembly PWA) om met vrienden te spelen. Elke dag is er een **daily challenge** van 10 voetballers die zichzelf in de ik-vorm beschrijven.

## Spelregels

- Een vraag start met 1 tip. Elke **5 seconden** komt er een tip bij, tot 5 tips. Je hebt **30 seconden** per vraag.
- Je kan meteen typen. Punten hangen af van het moment waarop je juist antwoordt: **100** (1 tip), **90**, **80**, **70**, **60** (5 tips), en de laatste 5 seconden nog **50**.
- Je mag zo vaak proberen als je wil, maar **elke foute poging kost 5 punten**. Niet geraden of gepast: 0.
- Voornaam + achternaam of enkel de achternaam is altijd juist ("Onana", "Lukaku", "Hazard" voor Eden én Thorgan).
- Tikfouten, hoofdletters en accenten maken niet uit ("aguero", "De Bruine" en "KDB" worden aanvaard). Ook wat **fonetisch juist** is telt: "kurtwa" (Courtois), "lukakoe", "kastanje" (Castagne), "mbape". Dat geldt voor elk vraagtype waar je een naam typt ([AnswerMatcher.cs](src/VoetbalQuiz.Server/Services/AnswerMatcher.cs)).
- Iedereen krijgt dezelfde 10 vragen per dag. Elke vraag kan je maar één keer spelen: herladen zet de klok niet terug. Je speelt de vragen in volgorde.
- Er is een klassement per dag en per maand, een online ratingklassement en (vanaf 1 november 2026) een all-time klassement.
- **Dagwinnaar:** na middernacht wordt de winnaar van de dag vastgelegd. Bij gelijke stand wint wie meer juist had, dan wie minder fout gokte, dan wie het eerst klaar was. De dagwinnaar krijgt **+50 punten** in het maandklassement (`DailyWinnerBonus`).
- **Statistieken:** je eigen cijfers, een eregalerij met records (meeste dagzeges, hoogste dagscore, eeuwige tweede, snelste vinger, scherpschutter, …), alle Gouden Ballen en de moeilijkste spelers.

- **Home:** start de daily, zie je voortgang, maak een online partijtje of doe mee met een open partijtje. Het daily-overzicht staat op `/daily`.
- **Menu onderaan:** Home, Klassement, Badges, Stats en Profiel. De daily en online spelen start je vanaf Home.
- **Profiel:** links je level, cijfers en badges; rechts de tabbladen Avatar, Level (XP-overzicht) en Account (wachtwoord, feedback, afmelden). Avatar kiezen: een bekende voetballer, of **zelf samenstellen**. Je kiest huidskleur, kapsel, haarkleur, gezichtsbeharing, shirtkleuren, patroon, rugnummer, bril en haarband. Je kan ook vertrekken van een voetballer en die aanpassen. Een zelfgemaakte avatar wordt als korte code opgeslagen (`c1:…`) met enkel waarden uit vaste paletten ([Avatars.cs](src/VoetbalQuiz.Shared/Avatars.cs)). De avatars zijn getekend (SVG), geen foto's.
- **Levels:** XP voor elke gespeelde vraag (+10), voor juiste antwoorden (punten / 5), voor een volledige dag (+50), voor 10 op 10 (+50) en per dagzege (+100). Elk level vraagt 100 XP meer dan het vorige en er is geen maximum. Titels gaan van Jeugdspeler tot Legende ([Levels.cs](src/VoetbalQuiz.Shared/Levels.cs)).
- **Beloningspopup:** na een volledige daily, special of online wedstrijd zie je met animaties hoeveel XP je bijkreeg (per onderdeel), hoe je levelbalk volloopt (met level-up en confetti) en welke badges je nieuw hebt. De server onthoudt wat je al gezien hebt (`SeenXpParts`, `SeenBadges`), dus XP of badges die later binnenkomen (bv. een dagzege na middernacht) verschijnen de volgende keer ([RewardPopup.razor](src/VoetbalQuiz.Client/Shared/RewardPopup.razor)).

- **Feedback:** via de strook "Bug of idee melden" op Home of via Profiel → Account. Spelers zien hun eigen meldingen en de status ervan. Admins zien alles en kunnen een status en antwoord geven. Admins zijn gebruikersnamen in de configuratie onder `Admins` (lokaal: `sander` in `appsettings.Development.json`).

### Spelers controleren en toevoegen (admin)

- Alle 253 spelers zijn tip per tip gecontroleerd met bronnen (vooral Wikipedia, plus Transfermarkt en sportmedia). Elke speler heeft een status, bronnen, thema-tags en een controledatum.
- **Enkel goedgekeurde spelers komen in de quiz.** Goedkeuren kan pas met minstens één bron, en tips die de naam verklappen worden geweigerd.
- Via Profiel → ⚙️ Admin → **Spelers** kan je spelers zoeken, filteren op status of thema, bewerken, goedkeuren of afwijzen, en nieuwe spelers toevoegen. De editor heeft zoeklinks naar Wikipedia en Transfermarkt.
- Een speler die je in het admin-paneel aanpast, wordt niet meer overschreven door de JSON-bestanden.
- Admin → **Leden** toont wie er geregistreerd is en wanneer die het laatst online was (`LastSeenAt`, hooguit om de 5 minuten bijgewerkt bij een API-verzoek, zie [LastSeenTracker.cs](src/VoetbalQuiz.Server/Services/LastSeenTracker.cs)). Het overzicht telt hoeveel leden er de laatste 24 uur en 7 dagen online waren.

### Vraagtypes en weekplanning

Er zijn 16 vraagtypes. Elke weekdag (behalve zondag, zie De Zondag) heeft in de daily een vast type **of een mix van types**, in te stellen via Admin → **Planning**:

| Type | Werking | Tijd | Punten |
|---|---|---|---|
| 🕵️ Wie ben ik? | 5 tips, typ de naam | 30 s | 100 → 50 |
| ⚡ Snelvuur | 4 opties, tik het juiste | 15 s | 50–100, sneller = meer |
| 🧭 Carrièrepad | clubs verschijnen één voor één, typ de speler | ±25 s | 100 → 50 |
| 🧩 Wie hoort er niet bij? | tik de vreemde eend | 15 s | 50–100 |
| 📅 Raad het jaar | kies het jaartal | 15 s | 100 / 75 / 50 / 25 |
| 😀 Emoji-raadsel | typ de speler of club | 15 s | 100 → 50 |
| 📋 Opstelling | vul 6 namen van een basiself aan | 60 s | tot 200 per opstelling (5 per dag) |
| 🔄 Wissel | een spraakmakende transfer, feit per feit (wanneer, bedrag, van, naar, tip) | 26 s | 100 → 50 |
| 🔢 Rugnummer | een shirtnummer, dan positie, land, club en een tip | 26 s | 100 → 50 |
| 👤 Mannetje | een getekende avatar: donker silhouet → wazig in kleur → scherp → 2 tips | 26 s | 100 → 50 |
| 🔍 Close-up | een foto van een speler of stadion, eerst heel wazig; elke 5 s wordt hij een stap scherper (5 stappen, de laatste is scherp); typ wie of wat het is | 35 s | 100 → 80 (5 per stap) |
| 🌀 Kluts in de zestien | de letters van een spelersnaam door elkaar; elke 4 s valt per woord een letter juist | 26 s | 100 → 50 |
| 🏃 Counter | zoveel mogelijk van 25 spelers in 150 s, met telkens hun duidelijkste tip; doorspelen mag, fout kost niets | 150 s | 20 per speler, tot 500 (2 per dag) |
| 🪪 Spelersfiche | een fiche zonder naam: lengte, geboortejaar, positie, interlands, nationaliteit en club klappen elke 4 s open; een foute naam opent meteen het volgende veld (geen strafpunten), fout met alle 6 velden open = 0 | 30 s | 100 → 50 (10 per veld) |
| 🤝 De Makelaar | deadline day: een portefeuille van 8 spelers en 5 telefoontjes van clubs met 2 of 3 eisen. Tik de enige speler die past en verkoop hem; elke speler verkoop je één keer (3 lokkers blijven over), een foute deal kost de kaart en het telefoontje. Eén keer de scout bellen laat een speler wegvallen die nergens past | 90 s (klok 23:58:30 → middernacht) | 60 per deal + commissie tot 33 (naar rato van de juiste deals en de resterende tijd, enkel als alle telefoontjes afgehandeld zijn), dus 333 per ronde; scout −40; een dag met enkel De Makelaar heeft 3 rondes (999) |
| 🎯 Het Gat | een carrièrepad met één ontbrekende club (nooit de eerste of laatste, geen huurbeurt, geen club die twee keer voorkomt); typ de club, of vraag 4 keuzes (daarna is een foute keuze meteen het einde) | 30 s | 100 → 50 (sneller = meer), −5 per foute club, de helft met de keuzes |
| 🏆 Eindstand | een eindklassement (top 6 van een competitie, of een groep van België op een WK, EK of in de kwalificatie) met één lege rij; typ de ploeg, of vraag 4 keuzes (daarna is een foute keuze meteen het einde) | 30 s | 100 → 50 (sneller = meer), −5 per foute ploeg, de helft met de keuzes |
| ⚖️ De Weegschaal | 3 weegschalen met links en rechts 1 tot 4 spelers en een maatstaf (interlands, goals, ...); tik de kant die samen het zwaarst weegt, daarna kantelt de weegschaal en verschijnen de getallen | 40 s (12 s per weegschaal plus de pauzes) | per juiste weegschaal 34/33/33 → de helft (sneller = meer), deelpunten tellen |
| 🔗 Koppelen | Een dag op zich: 4 rondes met elk 5 kaartjes links (bv. spelers) en 5 rechts (bv. rugnummers); tik links en rechts om ze te koppelen, de laatste koppeling legt de app zelf. Wie stopt of de app verlaat, stuurt de gelegde lijnen in | 45 s per ronde | 50 per juiste koppeling × de snelheid (100 → 50 %), 250 per ronde, deelpunten tellen |
| 🔀 Op volgorde | tik 4 kaartjes aan in de juiste volgorde (bv. van oud naar jong); de waarden verschijnen na afloop | 30 s | 100 × juiste paren / 6 |
| 📰 De Zondag | vaste rubriek elke zondag: 4 krantenartikels (verslag, interview of dossier) met elk precies 3 gaten; tik een gat aan en vul het in, in de volgorde die je wil. Namen opnieuw proberen mag, een getal gok je één keer | 20 s per gat (60 s per artikel) | ruim 83 per gat, 250 per artikel; getal: exact 83, één stap ernaast 33, twee 17, verder 0 |
| 🔎 Detectivedag | 6 tot 8 verdachten en 4 tot 8 getuigenverklaringen (voetbalfeiten over de dader) in vaste volgorde; 2 staan open bij de start. Schrap verdachten met een tik (enkel een hulpmiddel) en wijs de dader aan. Twee beschuldigingen per zaak | 180 s per zaak | vier zaken per dag; 250 met de 2 eerste getuigen, 35 minder per extra getuige (min. 75); de helft na een foute beschuldiging, 0 na twee |
| 🗺️ Kaart | kaartdag in twee delen op dezelfde kaart van een land (België, Frankrijk, Italië, Spanje, Duitsland of het Verenigd Koninkrijk), 10 spelden één voor één. Deel 1: kies per speld de club (gedeeld stadion: alle clubs). Deel 2: de club staat bij de speld, kies het stadion. Overslaan = fout | 180 s per deel | 50 punten per speld: per deel 500 × juist / totaal (deel 1: clubs, deel 2: spelden); samen 1000 |
| 📋 Lijst | vul een hele lijst aan (bv. alle winnaars van de Gouden Bal sinds 1990). Een naam vult al zijn rijen en telt één keer; wie exact een gevonden naam opnieuw typt ("Ronaldo"), krijgt niet via de achternaam een andere ("Cristiano Ronaldo"). Fout kost niets, max. 150 pogingen | 200 s | 1000 × gevonden namen / aantal namen (solo-type, één vraag) |

- **Mix:** de vragen gaan om beurten over de gekozen types, zolang de dag onder 10 vragen en 1000 punten blijft (een opstelling en een counter tellen voor twee). Een mix van álle types geeft 9 vragen en laat de laatste types van de lijst vallen; kies dus liever een paar types. De verdeling staat in `QuestionTypes.Mix`.
- **Kluts en counter** gebruiken de spelers (net als "Wie ben ik?"), niet de vragenbank. Een speler komt nooit twee keer voor in dezelfde reeks. Wissel, rugnummer en mannetje staan in de vragenbank (`wissel.json`, `rugnummer.json`, `mannetje.json`), nog met status "te keuren". Op volgorde staat in `volgorde.json` en zit niet in de vaste weekplanning, wel in specials, online en de mix (niet in een derby).
- **Solo-types** (`QuestionTypeInfo.Alone`: De Zondag, Detectivedag, Kaart en Lijst) vullen in hun eentje een hele dag van 1000 punten, met één of meer vragen. Ze komen nooit in een mix (het admin-paneel weigert de combinatie; komt ze toch binnen, dan valt het solo-type weg), niet online of in een derby, niet in de badge Allrounder. Staat zo'n type uit, dan wordt een special met enkel dat type "Wie ben ik?". Enkel goedgekeurde items worden gespeeld. XP: hun vragen tellen samen als een volle dag en ook hun deelpunten tellen mee; het dagoverzicht toont een deelscore als "deels". In de weekplanning kies je van de solo-types enkel de kaart: De Zondag staat vast op zondag, de Detectivedag speel je als special.
- **De Zondag** (type `Krant`, `krant.json`) is de vaste daily van elke zondag: 4 artikels van 250 punten, samen 1000. De planning kan zondag niet wijzigen (`QuestionTypes.ResolveSchedule`); staat het type uit, dan wordt zondag een mix. Het komt nooit in een mix, online of een derby, wel in een special met enkel dit type. Gaten schrijf je als `[[Jan Vertonghen / Vertonghen : speler]]` of `[[#69 : minuut]]` (stap voor deelpunten: `[[#115~5 : miljoen euro]]`). Elk artikel heeft precies 3 gaten (zo weinig mogelijk jaartallen: liever namen), en een test controleert dat geen artikel een antwoord van een ander toont. Voor 5 zondagen zijn 20 artikels nodig.
- **Detectivedag** (`detective.json`) is een dag van vier zaken van 250 punten (samen 1000), als dag in de weekplanning of als special, nooit in een mix of online. Elke verklaring zegt zelf welke verdachten ze uitsluit (`excludes`); de controle eist dat na alle verklaringen enkel de dader overblijft, dat geen verklaring de dader uitsluit en dat de dader na de 2 eerste verklaringen nog niet vastligt. Een gespeelde zaak houdt haar verdachten (volgorde) en dader.
- **De Makelaar** (`makelaar.json`) speelt in de daily, de mix, specials en online. Een dag met enkel dit type heeft 3 rondes (`QuestionRules.MakelaarPerDay`; de mix gaat nooit boven het `PerDay` van een type). Eisen gebruiken waar het kan een veld van de spelersfiche (`positie`, `land`, `minLengte`, `maxLengte`, `geborenVanaf`, `geborenTot`, `minInterlands`, `maxInterlands`), hoogstens één vrije eis per telefoontje. `MakelaarTests` controleert met `fiche.json` dat elk antwoord aan zijn eisen voldoet, dat niemand anders uit de portefeuille past en dat de lokker afvalt; zet dus elke speler van een portefeuille ook in `fiche.json`. Een lokker mag het antwoord van een later telefoontje zijn (de val: wie hem te vroeg verkoopt, mist hem later). Een ronde die in een reeks zit, houdt haar portefeuille en antwoorden.
- **Close-up** (`close-up.json`, foto's in `Data/photos`) speelt in de daily, de mix, specials en online, enkel met goedgekeurde items. Enkel vrije Commons-foto's (CC0, publiek domein, CC BY, CC BY-SA; geen NC of ND, want vervagen is een bewerking). Elke foto is één WebP van max. 1200 px aan de lange kant, met een willekeurige id van 12 tekens als naam en zonder metadata. De server vervaagt per stap (`QuestionRules.CloseUpBlurs`, SkiaSharp; wazige stappen op max. 450 px) en geeft enkel een ondertekend adres van de stap die de klok vrijgaf (`CloseUpPhotos.Url`). Vervagen gebeurt nooit in de browser: een CSS-vervaging stuurt de scherpe foto mee. Fotograaf, licentie en Commons-pagina komen pas na afloop. In de admin zie je de 5 stappen.
- **Het Gat** heeft geen eigen bestand: het speelt de carrièrepaden van `carriere.json` (`QuestionTypes.Bank`). De picker kiest per vraag het gat (voorrang voor een club die in minstens 3 paden staat) en de 4 keuzes (lokkers die in andere paden naast de club of zijn buren staan) en bewaart ze in `Blanks` en `Choices`, zodat iedereen hetzelfde krijgt. Clubnamen herkent `HetGat`: voorvoegsels vallen weg ("KRC Genk" = "Genk"), een aliaslijst ("Spurs", "Standard Luik") en één opvallend woord ("AGOVV"), nooit een woord dat bij meerdere clubs hoort ("Brugge", "Madrid"). Een gat en een carrièrepad over dezelfde speler komen liefst niet samen in een reeks.
- **Eindstand** (`eindstand.json`) heeft per tabel de competitie en het seizoen (of "WK 2018" en "groep G"), de soort (`competitie`, `eindronde`, `kwalificatie`), de ploegen met hun punten van de eerste naar de laatste en minstens 3 lokkers. De picker kiest per vraag het gat en de 4 keuzes en bewaart ze in `Blanks` en `Choices`, zoals bij Het Gat. België is nooit het gat, en in een kwalificatiegroep komt het gat enkel in de top 3 (`Eindstanden.Gaps`). De moeilijkheid is die van de tabel: een ster minder als de kampioen ontbreekt, een ster meer vanaf de vijfde plaats. Ploegnamen herkent `HetGat`, plus de `aliases` per ploeg (de naam van nu na een fusie).
- **De Weegschaal** (`weegschaal.json`) heeft per maatstaf een vraag, een eenheid en minstens 12 spelers met hun getal. De picker stelt per vraag zelf 3 weegschalen samen (`Weegschalen.Compose`): meestal 3 tegen 3, soms 1 tegen 3 of 2 tegen 4, en de zwaarste kant weegt minstens 25 meer, maar hoogstens 15 % (of 50 bij kleine totalen). De namen en getallen gaan mee in `Choices`, zodat een gespeelde vraag klopt als de maatstaf later bijgewerkt wordt. Enkel goedgekeurde maatstaven (één fout getal kan een weegschaal omkeren); een maatstaf draagt hoogstens 2 vragen per reeks.
- **Koppelen** (`koppelen.json`) heeft per thema een vraag, twee kolomnamen en minstens 10 paren (`left`, `right`, eventueel `sub`). De picker trekt per vraag 5 paren met één oplossing (`Koppelingen.Compose`): elk kaartje links en rechts één keer, geen kaartje rechts dat een woord van zijn partner bevat, en bij `numeric` getallen minstens `minGap` uit elkaar (de rechterkolom staat dan van klein naar groot). De set en de volgorde op het scherm gaan mee in `Choices`; de koppeling gaat pas na het insturen naar de client. Enkel goedgekeurde thema's; een thema draagt hoogstens 2 rondes van een dag, en de tweede ronde trekt dan andere kaartjes links.
- **Scherm verlaten:** wie tijdens een vraag van de daily, een special of de academie de app verlaat (andere app, ander tabblad, scherm uit; `visibilitychange`), stopt die vraag: zoals "Ik pas", met de deelpunten tot dan. Dat gebeurt in de client: het houdt opzoeken op hetzelfde toestel tegen, niet op een tweede toestel. Online geldt het (nog) niet.
- **Kaartdag:** twee vragen van 500 punten (deel 1 de clubs, deel 2 de stadions) op dezelfde kaart, elk met een eigen klok; deel 2 heeft een andere geschudde volgorde, maar voor iedereen dezelfde. Deel 1 noemt nooit een stadion. De kaarten staan in `kaart.json`: één per land, competitie en seizoen, elk met een land (`country`: BE, FR, IT, ES, DE, GB; zonder land = België) en precies 10 spelden binnen de grens van dat land. Per kaartdag (weekplanning) en kaartspecial kiest de admin het land of "willekeurig"; zonder goedgekeurde kaart van dat land kiest de server willekeurig (eerst het thema van de special, dan liefst een ander land dan de vorige kaartdag). De admin toont per land hoeveel goedgekeurde kaarten er zijn; een kaart die al gespeeld is, verandert niet meer van spelden of clubs (een nieuw seizoen is een nieuwe kaart). Elke gok draagt het nummer van de speld mee, zodat een dubbele tik niet voor de volgende speld telt.
- **Feedback in voetbaltaal:** een foute gok is "Voorlangs!", "Naast!", …; juist is "Binnen!" of "Zitten!", met de maximumscore "In de winkelhaak!", deelpunten "Tegen de lat!" en niets "Afgefloten." ([Commentary.cs](src/VoetbalQuiz.Shared/Commentary.cs)).
- **Type uitschakelen:** in Planning zet je een type aan of uit. Een type dat uit staat, komt niet meer in de daily of specials (de vragen blijven bewaard). Een dag met enkel dat type wordt een mix van de types die nog aan staan. Minstens één type blijft altijd aan. Een daily die al gestart is, verandert niet.

Elke dag is maximaal 1000 punten waard. De vragen voor de nieuwe types staan in de **vragenbank** (`Data/questions/*.json` en Admin → **Vragen**), met bronnen en status, net zoals spelers. De planning toont per type hoeveel weken voorraad er nog is. Zijn er te weinig vragen van een type, dan wordt het die dag "Wie ben ik?".

### Klassementen

Eén klassementscherm met vier tabbladen (zie [docs/backlog/002](docs/backlog/002-herwerking-klassementen.md), [041](docs/backlog/041-all-time-klassement.md) en [044](docs/backlog/044-all-time-gemiddelde.md)). Dag en maand zijn de klassementen waar het om draait; all-time kijkt naar alles samen:

- **Vandaag:** enkel de daily van vandaag.
- **Maand:** daily en specials samen. Maandpunten = daily-scores + special-scores + podiumbonussen. Je kan bladeren naar vorige maanden.
  - Podiumbonus: de top 3 van elke daily en special krijgt +100 / +50 / +25, zodra die dag of special afgelopen is.
  - De top 3 van de maand krijgt een beker; de eerste de Gouden Bal. Alle waarden staan in [MonthRules.cs](src/VoetbalQuiz.Shared/MonthRules.cs).
  - **Online telt niet meer mee** sinds oktober 2026 (`MonthRules.OnlineCountsUntil`). Oudere maanden houden hun oude telling (100 per wedstrijd + 100 per tegenstander die je achter je liet, 20 beste wedstrijden), zodat een afgelopen stand niet verschuift.
  - **Als de stand op tv:** de top 3 staat in een groene prijzenzone, en vanaf 10 spelers staan de onderste 3 in een rode degradatiezone (enkel een prikkel, zonder gevolg). In de lopende maand staat bij elke rij een pijltje tegenover de stand op het einde van gisteren (▲ gestegen, ▼ gezakt, – gelijk, • nieuw); een afgelopen maand is definitief en toont geen pijltjes. Jouw rij heeft een gele rand en het label "jij", en blijft boven- of onderaan in beeld plakken tot je ernaartoe scrolt.
- **Online:** de Elo-rating van de online wedstrijden, los van de maand (`/api/leaderboard/online`).
- **All-time** (pas zichtbaar vanaf 1 november 2026; [AllTimeService.cs](src/VoetbalQuiz.Server/Services/AllTimeService.cs), `/api/leaderboard/alltime`): je gemiddelde per vraag × een bonus voor volume, over daily, specials en online vanaf oktober 2026 (`MonthRules.AllTimeFrom`). Alle getallen staan in `MonthRules.AllTime*`.
  - Je staat erin vanaf 60 vragen. Zit je eronder, dan zie je bovenaan hoeveel vragen je al hebt.
  - Score = kwaliteit × volume × 1000. Kwaliteit = (som van je scores per vraag + 60 × het gemiddelde van iedereen) / (je vragen + 60), met score per vraag = punten / maximum. Volume = 1 + 0,12 × log2(vragen / 60).
  - Een vraag van een solo-type telt zoals bij de XP (`QuestionTypes.PlayedWeight`). Van een afgesloten daily of special telt elke vraag zodra je er één van begon (niet gespeeld = 0); van een lopende elke vraag die je begon (nog niet beantwoord = 0). De Academie telt niet mee.
  - Online: gespeelde wedstrijden met minstens 2 spelers, ook als ze stopten omdat iedereen vertrok. Elke afgelopen vraag telt voor iedereen die meedeed (niet beantwoord of vertrokken = 0), met de basisscore zonder positiebonus en met half gewicht in het gemiddelde. Hoogstens 30 online vragen per dag. Derbyvragen tellen enkel voor het minimum, niet voor het gemiddelde of de volumebonus.
  - De stand beweegt elke dag. De pijltjes vergelijken met de stand aan het begin van vandaag. Er zijn geen zones en geen beloning.
  - Onder de naam staan je vragen, je gemiddelde, de bekers (top 3 van een maand) en de Gouden Ballen.
  - Wie op het einde van een dag eerste stond, wordt vastgelegd in `AllTimeLeaders` (bij een gelijke stand allebei). Het spelersprofiel toont dat als "dagen 1e all-time".

Specials houden hun eigen klassement op de specialpagina; hun punten tellen mee in de maand.

### Gouden Bal

- Wie op het einde van de maand **bovenaan het maandklassement** staat, wint de **Gouden Bal**. Bij een gedeelde eerste plaats krijgen ze hem allebei.
- Elke Gouden Bal is voor altijd een **kleine ster op het shirt** van je avatar (drie per rij, max. 9 getekend).
- De winnaar draagt de **hele volgende maand een gouden rand** rond de avatar; daarna gaat die over naar de volgende winnaar.
- De eerste keer dat je na de toekenning Home opent, komt de **uitreiking** groot over het scherm: de winnaar met de nummers 2 en 3 (één keer per speler, enkel als je toen al een account had). Op de **eerste dag van de maand** staat de nieuwe Gouden Bal ook als strook bovenaan Home ("Gouden Bal oktober"). Op Stats staat de lijst van alle Gouden Ballen.
- De server legt de winnaar één keer vast bij het eerste verzoek nadat de maand ook in UTC voorbij is (in België tussen 1 en 2 uur op de eerste). Loopt er nog een special die in die maand startte, dan wacht hij tot die afgelopen is; de aankondiging komt dan op de dag van toekenning. De winnaar wordt bewaard in de tabellen `GoldenBalls` en `GoldenBallMonths` ([GoldenBallService.cs](src/VoetbalQuiz.Server/Services/GoldenBallService.cs)), zodat sterren niet meer verschuiven. Badges: Gouden Bal, Zilveren Bal (tweede), Titelverdediger (twee maanden na elkaar), Gouden hattrick (3) en Messi-niveau (8).

### Specials

- Via Admin → **Specials** plan je een themadag. Er zijn sjablonen voor Champions League, Christmas, New Year, Halloween, Sinterklaas, Gouden Schoen en "eigen special". Je kiest de datum (van … tot …) en de vragen: alle spelers met een of meer thema's, of zelf een selectie.
- **Affiches:** De Topper (Anderlecht – Club Brugge), de Clasico (Standard – Anderlecht) en de Derby der Lage Landen (België – Nederland). Die combineren twee thema's en verschijnen op de homepagina als wedstrijdbanner in de clubkleuren. De spelers hebben daarvoor de tags `anderlecht`, `club-brugge`, `standard` en `oranje`.
- **Thema's:** Rode Duivels Special, Legendes Special (alle klassiekers, tag `legende`) en Transfer Deadline Day (1 september: wissel en carrièrepad). Elk sjabloon stelt zelf de passende vraagtypes voor.
- Op die dag(en) verschijnt de special bovenaan de homepagina. Elke special heeft een eigen klassement dat niet meetelt voor de daily. De winnaar krijgt een beker en de badge "Specialist".
- Zolang niemand de special speelde, kan je alles wijzigen of hem verwijderen.

### Badges, seizoenen en head-to-head

- **57 badges** (brons, zilver, goud): regelmaat (7 dagen op rij, volle week), snelheid, per vraagtype (Historicus, Scout, Bondscoach, Emoji-expert, …), thema's (Rode Duivels-fan, Champions League-kenner), online (Partijtjeskoning, Vol partijtje, Elo-meester), Gouden Bal (Zilveren Bal, Titelverdediger, Gouden hattrick, Messi-niveau), lange adem (Seizoenkaart, IJzeren man, GOAT) en karakter (Clean sheet, Doorzetter, Op de valreep). Bekijk ze via **🎖️ Badges** in het menu, met je voortgang per badge.
- **Seizoenen:** elke maand is een seizoen. De top 3 van het maandklassement krijgt een beker in de prijzenkast.
- **Spelersprofiel:** tik op een naam in een klassement. Je ziet hun badges en bekers, en **jij tegen hen**: onderlinge daily-dagen en online wedstrijden.

### Online mode

- Maak een partijtje (naam + 2 tot 8 plaatsen) en kies een **vraagtype**, of met 🎲 **Mix** meerdere types. Enkel de types die aan staan in Admin → Planning kan je kiezen. Anderen zien het partijtje (met het type) live in de lobby en kunnen meedoen. De organisator start.
- De vragen, tijden en punten zijn dezelfde als in de daily (`QuestionEngine`); een mix volgt dezelfde verdeling (`QuestionTypes.Mix`, bv. 5 vragen bij enkel opstellingen). Bovenop je punten komt een **positiebonus** voor wie het eerst juist is: 1e +50, 2e +30, 3e +15 ([MatchRules.cs](src/VoetbalQuiz.Shared/MatchRules.cs)). Deelpunten (een jaartal er net naast, een half ingevulde opstelling of counter) tellen ook, maar zonder bonus.
- Een vraag stopt zodra iedereen klaar is (juist, gepast of een keuze gemaakt). Daarna zie je 6 seconden het antwoord en de volgorde.
- Spelers en vragen uit de daily van vandaag komen niet voor, zodat online spelen de daily niet verklapt. Online kiest willekeurig en verstoort de rotatie van de daily niet.
- Wordt een type uitgeschakeld voor het partijtje start, dan valt het uit de mix; blijft er niets over, dan kan het partijtje niet starten.
- Live updates gaan via SignalR (`/hubs/match`). De klok en de punten zitten op de server; `MatchEngine` zet de wedstrijden elke 250 ms verder.
- Het online klassement staat los van de daily en van het maandklassement: een **Elo-rating** (iedereen start op 1000), te zien op het tabblad Online van het klassement. In de stats staan online records: meeste zeges, hoogste rating, snelste schutter, onklopbaar, … Een wedstrijd levert ook XP op (+25, winst +75). Een zege is alleen eerste eindigen met minstens twee spelers die bleven (`MatchRules.IsWin`): een **gelijkspel** telt voor niemand als zege (wel een half punt voor de rating), en wie als enige overblijft wint niets.

**Vragenrotatie:** voor een nieuwe dag kiest de app de spelers die het langst geleden gevraagd werden; nooit gebruikte spelers komen eerst. Met 197 spelers duurt het ongeveer 20 dagen voor een speler terugkomt. Hoe meer spelers in de database, hoe langer ze wegblijven.

De timing en puntentelling zitten op de server. De app krijgt alleen de tips die al vrijgegeven zijn, en het antwoord pas nadat je geantwoord hebt.

Alle regels staan op één plek: [GameRules.cs](src/VoetbalQuiz.Shared/GameRules.cs). Wil je bijvoorbeeld 3 seconden tussen de tips? Pas `HintIntervalSeconds` aan.

## Projectstructuur

| Map | Inhoud |
|---|---|
| `src/VoetbalQuiz.Client` | Blazor WebAssembly PWA (schermen, installeerbaar op je gsm) |
| `src/VoetbalQuiz.Server` | ASP.NET Core API + hosting van de app, Identity (accounts), EF Core |
| `src/VoetbalQuiz.Shared` | Spelregels en gedeelde datatypes |
| `src/VoetbalQuiz.Server/Data/players/*.json` | De spelersdatabase met de tips |
| `tests/VoetbalQuiz.Tests` | Unit tests (puntentelling, antwoordherkenning, quizverloop) |

### CSS

De stijl staat in `src/VoetbalQuiz.Client/wwwroot/css`, opgesplitst per onderdeel. Elk bestand zegt bovenaan wat erin hoort.

| Bestand | Inhoud |
|---|---|
| `tokens.css` | Kleuren, maten en lettertypes als variabelen op `:root`, en `.surface-light` |
| `base.css` | Reset, html/body, het voetbalveld, focusring, tikfeedback, paginaovergangen, hulpklassen, Blazor-standaard |
| `components/*.css` | Gedeelde onderdelen: knoppen, tegels, koppen, formulieren, laden en fouten, avatar, sheet, iconen, podium, beloningspopup, kaart |
| `screens/*.css` | Eén bestand per scherm of spelonderdeel (home, vraag, vraagtypes, klassement, online, admin, derby, ...) |

- **De volgorde in `index.html` telt**: tokens, base, components en dan screens. Een schermregel mag een componentregel overschrijven, niet omgekeerd. Een nieuw bestand voeg je daar toe; de service worker cachet elk `.css`-bestand vanzelf.
- **Waar zet je iets?** Stijl voor één scherm gaat naar `screens/`. Iets wat op meerdere schermen terugkomt, gaat naar `components/`. Een nieuwe kleur of maat die vaker terugkomt, wordt een variabele in `tokens.css`.
- **Naar component-CSS (stap 2):** stijl die maar bij één Razor-component hoort, verhuist geleidelijk naar een `Component.razor.css` (Blazor CSS-isolatie). Dat gebeurt wanneer we dat component toch aanpassen.

## Lokaal draaien

Vereist: .NET 10 SDK en Podman.

Snelste weg: `pwsh scripts/start-local.ps1` controleert .NET en Podman, start de Podman-machine en de database als die nog niet draaien, en zegt of de app al bezig is. In Claude Code doet `/start-app` dat en start daarna ook de app. Met de hand:

1. Start de database: een PostgreSQL-container `voetbalquiz-db` op poort 5433. De data staat in het volume `voetbalquiz-pgdata` en blijft bewaard.

   ```bash
   pwsh scripts/start-db.ps1
   ```

2. Start de app:

   ```bash
   dotnet run --project src/VoetbalQuiz.Server --launch-profile http
   ```

Open daarna http://localhost:5174. Bij elke start voert de server de databasemigraties uit en laadt hij de spelers uit de JSON-bestanden. De connection string voor ontwikkeling staat in `appsettings.Development.json`.

Opnieuw beginnen met een lege database: `podman rm -f voetbalquiz-db` en `podman volume rm voetbalquiz-pgdata`, en daarna het script opnieuw.

Testen:

```bash
dotnet test
```

## Spelers toevoegen of tips verbeteren

Pas een JSON-bestand aan in `src/VoetbalQuiz.Server/Data/players/` (of voeg een nieuw bestand toe) en herstart de server. Spelers worden op naam bijgewerkt.

```json
{
  "name": "Kevin De Bruyne",
  "answers": ["De Bruyne", "KDB"],
  "country": "België",
  "competition": "Premier League",
  "era": "modern",
  "difficulty": 1,
  "hints": ["5 zinnen in de ik-vorm, van vaag naar duidelijk"]
}
```

- `answers`: extra aanvaarde antwoorden naast de volledige naam (achternaam, bijnaam).
- `era`: `modern` of `classic`. Er komen maximaal 2 klassiekers per dag in de challenge.
- `difficulty`: 1 = iedereen kent het, 2 = makkelijk, 3 = voetbalfan, 4 = moeilijk, 5 = echte kenner. Een challenge loopt van makkelijk naar moeilijk; het beginscherm toont het gemiddelde als 0–5 sterren.

Bij een nieuwe dag worden 10 spelers gekozen die nog het minst gevraagd zijn. De dag wisselt om middernacht Belgische tijd.

## Hosten op Azure

De app draait op https://truitje-trek.azurewebsites.net (abonnement "Visual Studio Enterprise Subscription" in de tenant `claestomoutlook.onmicrosoft.com`, resourcegroep `rg-truitje-trek`, waarop je Contributor bent). Alles staat in France Central: in deze subscription is West Europe geblokkeerd voor PostgreSQL en hebben North Europe en UK South geen quotum voor B1.

| Onderdeel | Resource | Kost |
|---|---|---|
| Web-app | `truitje-trek` op het Linux-plan `truitjetrek-plan` (B1) | ±€12 per maand |
| Database | PostgreSQL Flexible Server `truitjetrek-database` (Burstable B1ms, 32 GB, versie 17), database `voetbalquiz` | ±€15–16 per maand |

Het oude adres https://truitjetrek.azurewebsites.net (web-app `truitjetrek` in `tbooking-rg`, "Azure subscription 1") toont enkel nog een verhuispagina met een link naar het nieuwe adres. Die pagina schakelt ook de oude geïnstalleerde PWA uit. De naam `truitjetrek` kon niet mee: na het verwijderen houdt Azure een naam voor andere tenants dagen tot maanden vast.

Een nieuwe versie publiceren:

```bash
pwsh scripts/deploy-azure.ps1
```

De omgeving opnieuw opzetten of de instellingen herstellen: `pwsh scripts/setup-azure.ps1`. Het script slaat over wat al bestaat.

- Bij het opstarten voert de app zelf de migraties uit en laadt ze de spelers en vragen.
- **Always On** staat aan. Anders slaapt de app in en lopen de online wedstrijden en de dagafsluiting niet. **WebSockets** staan aan voor SignalR, en de app werkt alleen via HTTPS (nodig voor de PWA).
- **Eén instantie, niet uitschalen.** De app gaat ervan uit dat er precies één serverinstantie draait: `MatchEngine` zet de wedstrijden verder in die ene instantie, de SignalR-groepen hebben geen backplane en een paar gegevens (avatars, levels) staan in een geheugencache. Gelijktijdige schrijvers binnen die instantie (de engine en verzoeken) vangt `Match.Version` op: wie botst, begint opnieuw vanaf een verse toestand. Met twee instanties kan een vraag twee keer afgerekend worden en missen spelers seintjes; dat vraagt eerst een backplane en een gedeelde cache.
- De connection string (`ConnectionStrings__Quiz`) en de admins (`Admins__0`, …) staan in de app-instellingen van de web-app, niet in git. Alleen Azure-diensten mogen met de database verbinden.
- Logs bekijken: `az webapp log tail -g rg-truitje-trek -n truitje-trek --subscription "Visual Studio Enterprise Subscription"`.

### Aanmelden met Google

De knop "Doorgaan met Google" verschijnt pas wanneer `Authentication:Google:ClientId` en `Authentication:Google:ClientSecret` ingesteld zijn. Een bestaand account wordt **niet** automatisch gekoppeld op basis van het e-mailadres: bij registreren wordt dat adres niet bevestigd, dus het kan dat van iemand anders zijn. Bestaat er al een account met het Google-adres, dan meldt de speler zich één keer aan met gebruikersnaam en wachtwoord en wordt Google daarna gekoppeld (enkel als het door Google bevestigde adres dat van het account is). Een Google-account zonder bevestigd e-mailadres wordt geweigerd. Na het aanmelden ga je enkel naar een pad binnen de app (`ReturnPath.Safe` in Shared, gebruikt door client en server). Een nieuwe speler kiest eerst een gebruikersnaam en kan later in Profiel een wachtwoord instellen.

1. In de [Google Cloud Console](https://console.cloud.google.com/), project **Truitje Trek**: stel onder *Google Auth Platform* het toestemmingsscherm in (extern, app-naam "Truitje Trek") en maak een OAuth-client van het type *Webapplicatie* aan met als redirect-URI's:
   - `https://truitje-trek.azurewebsites.net/signin-google`
   - `http://localhost:5174/signin-google`
2. Lokaal (bewaard buiten git):
   ```bash
   dotnet user-secrets --project src/VoetbalQuiz.Server set "Authentication:Google:ClientId" "<client-id>"
   dotnet user-secrets --project src/VoetbalQuiz.Server set "Authentication:Google:ClientSecret" "<client-secret>"
   ```
3. Op Azure als app-instellingen `Authentication__Google__ClientId` en `Authentication__Google__ClientSecret`:
   ```bash
   az webapp config appsettings set -g rg-truitje-trek -n truitje-trek --subscription "Visual Studio Enterprise Subscription" --settings Authentication__Google__ClientId="<client-id>" Authentication__Google__ClientSecret="<client-secret>"
   ```

### Pushmeldingen

Om 19u (Belgische tijd, tot 23u) krijgt elke speler die de daily die dag nog niet speelde één pushmelding: "De daily wacht op je", met de reeks erbij als die loopt ([PushRules](src/VoetbalQuiz.Shared/PushDtos.cs)). Een special telt niet als gespeeld. De herinnering staat standaard aan en gaat uit in de spelersfiche, tab Account. Een browser stuurt pas meldingen na "Toestaan" van de speler, en die vraag mag enkel na een tik komen: daarom toont Home bovenaan een kaartje "Mis geen daily meer" zolang dit toestel nog niets koos. Op een iPhone werkt het enkel als de app op het beginscherm staat (iOS 16.4+); het kaartje legt dat uit.

- `DailyReminderService` kijkt om de 5 minuten wie aan de beurt is en onthoudt per speler de dag van de laatste herinnering (`AppUser.DailyReminderSent`), zodat niemand er twee krijgt. Dat kan enkel omdat er precies één instantie draait.
- Toestellen staan in `PushSubscriptions` (hooguit 10 per speler). Een toestel dat de pushdienst niet meer kent (404/410), wordt opgeruimd. Bij afmelden wordt het toestel losgekoppeld van de speler.
- De server stuurt enkel naar de pushdiensten van de grote browsers (Google, Mozilla, Apple, Microsoft).
- In de service worker staat de afhandeling in `wwwroot/push-sw.js` (geladen door beide service workers).

Pushmeldingen staan pas aan wanneer `Push:PublicKey` en `Push:PrivateKey` (VAPID) ingesteld zijn. Zonder sleutels toont de app er niets over.

1. Sleutels maken en lokaal zetten (bewaard buiten git):
   ```bash
   pwsh scripts/vapid-keys.ps1 -UserSecrets
   ```
2. Op Azure een **eigen** paar maken (`pwsh scripts/vapid-keys.ps1`) en als app-instellingen zetten:
   ```bash
   az webapp config appsettings set -g rg-truitje-trek -n truitje-trek --subscription "Visual Studio Enterprise Subscription" --settings Push__PublicKey="<publiek>" Push__PrivateKey="<privé>" Push__Subject="mailto:<adres van de beheerder>"
   ```

**De sleutels nooit wijzigen.** Elk abonnement hoort bij de publieke sleutel waarmee het gemaakt werd; met nieuwe sleutels krijgt geen enkel toestel nog meldingen tot de speler Home opnieuw opent. Testen kan enkel via HTTPS of localhost, en op een iPhone enkel vanuit de geïnstalleerde app.
