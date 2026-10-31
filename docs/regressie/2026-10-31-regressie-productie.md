# Regressie vóór productie – Truitje Trek (31 oktober 2026)

Getest op commit `e289b53` (main), als gepubliceerde Release-versie op http://localhost:5177 met een eigen database (`voetbalquiz_preview`), op gsm-formaat (375 px, steekproef op 320 px).
Drie testers speelden elk een deel door met een eigen origin (`a.`–`d.localhost`) en eigen testaccounts; de security-wachter en de spelregel-reviewer reviewden de diff apart. Live staat `deploy/20261026.171242` (`77a7c1a`).

Nieuw sinds de vorige deploy (11 commits): De Makelaar (`744445d`, 3 rondes per dag à 333 punten `3f89ede`), Close-up (`cce732b`), Het Gat (`c7d7c82`, migratie `HetGatKeuzes`), All-time klassement als vierde tab vanaf 1/11 (`f3a0dc1`), Spelersfiche: eerste drie velden samen open (`9adbcf7`), deploy enkel voor linux-x64 (`383e723`), en inhoud: 30 detectivezaken en 99 carrièrepaden (`99f7261`), 52 spelers en 115 vragen (`b24289d`), 150 snelvuurvragen (`cd4d3bf`).

## Conclusie

**Klaar voor productie.** Geen tester of reviewer vond een blokkerend probleem. De drie nieuwe types werken in een special en online, de kernlus (aanmelden, daily, special, klassement, academie, profiel, online, derby) werkt, admin-API's weigeren gewone spelers.

Vóór de **push** naar GitHub (niet vóór de deploy):
1. **De repo `sanderphilipsen/truiketrek` is publiek** (nagekeken via de GitHub API). Bij Close-up staat het foto-id leesbaar in het foto-adres (`QuestionEngine.cs:141`), en `close-up.json` koppelt dat id aan het antwoord. Wie de netwerktab opent, zoekt het antwoord en de scherpe foto meteen op. Die bestanden staan nog niet op origin. Ofwel de repo privé maken (sluit ook het bestaande lek van de hele vragenbank), ofwel het foto-adres opbouwen uit de vraag-id in plaats van het foto-id. Op origin staat ook `appsettings.Development.json` met het wachtwoord van de lokale database.

| Deel | Oordeel |
|---|---|
| Build, tests, migraties, publish, pakketten | ✅ groen |
| Beveiliging | ✅ geen blokkade; 1 hoog voor de push (publieke repo), 3 laag |
| Spelregels | ✅ geen blokkade; 2 middel |
| Nieuwe types (Makelaar, Close-up, Gat) in een special | ✅ klaar |
| Kernlus speler, academie, klassement, profiel | ✅ klaar |
| Online partijtjes, derby, toegang admin | ✅ klaar |

## Automatische controles

- `dotnet test -c Release`: **707 geslaagd, 0 gefaald, 1 overgeslagen** (`PostgresMigrationTests`: Testcontainers vindt Podman op Windows niet, ook niet met `DOCKER_HOST` naar de Podman-pipe).
- `dotnet ef migrations has-pending-model-changes`: geen openstaande modelwijzigingen. Enige nieuwe migratie `20261029122133_HetGatKeuzes`: 2× `AddColumn` `Choices text[] NOT NULL DEFAULT '{}'` op `DailyQuestions` en `MatchQuestions`. Enkel toevoegingen, geen dataverlies. Toegepast op de echte PostgreSQL-database `voetbalquiz_preview` bij het opstarten, zonder fouten.
- `dotnet publish -c Release`: slaagt; `GET /api/status` geeft `…+e289b53…`, `sfeer: "halloween"`; geen serverfouten bij opstart, migratie en seed.
- `dotnet list package --vulnerable --include-transitive`: niets (ook niet voor SkiaSharp 4.154.0).

## Beveiliging

Foto-endpoint vraagt aanmelding, HMAC-SHA256 met `FixedTimeEquals`, foto-id gevalideerd (`^[a-z0-9]{12}$`, geen path traversal), originelen niet statisch geserveerd. Testers bevestigden: enkel de stappen die de klok vrijgaf worden opgehaald; latere stappen, verzonnen handtekeningen en een handtekening van een andere stap geven 404. Makelaar en Gat lekken geen antwoorden; admin-endpoints onder `AdminPolicy`; geen secrets in de diff.

Kort na de deploy:
1. **Hoog (voor de push)** – publieke repo + leesbaar foto-id, zie voorwaarde 1.
2. Laag – `/api/leaderboard/alltime` rekent elke afgesloten maand bij elke oproep opnieuw uit (`MonthRankingService.cs:47-74`), zonder cache of rate limiting. Afgesloten maanden in `IMemoryCache` bewaren.
3. Laag – fotobron `Source` wordt zonder schemacontrole als `href` getoond (`QuestionEngine.cs:1205`); enkel `https` toelaten.
4. Laag – `CloseUpPhotos` rendert gelijktijdige verzoeken dubbel (`GetOrCreate` niet atomair), cache zonder `SizeLimit`; HMAC-sleutel per proces (na een herstart ≤ 5 s een kapotte foto).

## Spelregels

Gecontroleerd en in orde: Close-up per stap enkel het vrijgegeven adres, Gat-club `null` tot het einde en keuzes pas na `/keuzes`, Makelaar enkel het huidige telefoontje; `NoLeakTests` uitgebreid. `Mix` beperkt per type tot `PerDay` (Makelaar 3×333 = 999). Online sluit daily-items en spoilernamen uit. All-time gebruikt Belgische tijd en is vóór 1/11 verborgen (zo bedoeld, backlog 041).

- **Middel – Het Gat bewaart het gat als positie** (`QuestionPicker.cs:243-244`, `QuestionEngine.cs:168-172`). Wordt een gespeeld carrièrepad later aangepast (admin of seeder), dan verschuift het gat, kloppen de keuzes niet meer of wordt het antwoord leeg. Nog geen probleem op deploydag; bescherming zoals bij Krant/Kaart/Makelaar en een test toevoegen.
- **Middel – online geen maximum per type** (`QuestionTypes.cs` `Mix(types, questions)`). Een tafel met enkel De Makelaar en 10 vragen duurt ±15 min en verbruikt 10 van de 15 goedgekeurde rondes.
- Laag – voorraad telt Het Gat en Carrièrepad apart op dezelfde paden, ook paden met < 4 clubs (`AdminService.cs:194-196`, `StockAlertService.cs:43, 109`).
- Laag – Het Gat neemt ook paden in review (`QuestionPicker.cs:645`); bestaand beleid, Makelaar en Close-up enkel goedgekeurd.
- Laag – een Makelaar-dag telt 3 gespeelde vragen voor XP-gewicht (`PlayedWeight`); ontwerpkeuze.
- Laag – client kiest de Close-up-vraag op `Prompt.StartsWith("Welk stadion")` (`QuestionPlay.razor:~332`).

## Beslissen

- **De klok is niet sticky** bij De Makelaar (8 spelers) en Het Gat (lange paden): op 375 en 320 px scroll je timer en punten uit beeld om het invoerveld te bereiken.
- **"Gepast." voor alles:** passen, een fout gekozen Gat-antwoord, tijd om bij Close-up en herladen tonen hetzelfde label. Herladen stopt de vraag (bestaand gedrag sinds `ddcccfa`, online loopt de klok wel door).
- **XP na een derby-zege:** het zegescherm toont "+0 XP" terwijl eronder "Online wedstrijden +25" en "Online zeges +75" staan; verwarrend (mogelijk dagelimiet).

## 🟡 Klein: kan na de release

**Nieuwe types**
- Makelaar online: de scorebalk bovenaan blijft 0 tot de volgende vraag, terwijl de ronde al punten heeft.
- Makelaar: bij 0 deals en time-out staat "de scout kostte 40 punten" bij een totaal van 0; een foute deal verklapt wie de club zocht (mogelijk bedoeld).
- Close-up: na herladen verdwijnt de melding "Naast! … (−5)" (punten kloppen); antwoordfoto verschijnt ±1 s na de tekst; "Blijf in de app"-tekst erg klein.
- `/api/photos/{photo}/{step}` zonder handtekening geeft 200 met de SPA-pagina in plaats van 404.
- Een direct geopende `/special/{id}/vraag/1` slaat de startpoort over.
- Na een antwoord blijft de scrollpositie staan: op 320 px zie je de resultaatkop niet meteen.

**Kernlus**
- Halloween-maan ligt over de tab "Online" en de academieknop "›"; pompoenen over tekst onderaan (enkel vandaag).
- FAQ vermeldt All-time en de nieuwe types niet.
- "Volledige dagen +50" telt ook een volledige special.
- ✗-icoon naast een deelscore (75/50/25) op het eindscherm.
- "Spelersfiche" is zowel het profielscherm als een vraagtype.
- Eerste tik vlak na het laden van een vraag of resultaat werkt soms niet.
- Academie: kop "telt niet mee", knop "Je komt in het klassement van die dag".
- Zegescherm toont kort het oude level ("Lv 1").
- `/admin` als gewone speler: enkel een melding, geen weg terug.
- Console: `<link rel=preload> has an invalid href value` op elke pagina.

**Al gekend en nog zo**
- Kleine tikdoelen: klassement-tabs 36 px, Home-chips 32 px, "Ik pas" ±20 px.
- Anonieme 401 op `/api/account/me` vóór het aanmelden.

## Dekking

- **Nieuwe types (a.):** drie specials met Makelaar, Close-up en Gat (20 vragen): juist, fout, deels, scout, "Ik stop", tijd laten aflopen, herladen, keuzes tonen, fout gekozen keuze, foto-stappen en geraden foto-URL's, eindscherm, badge "Feestganger", special- en maandklassement, 320 px.
- **Kernlus (b.):** registreren, aan- en afmelden, fout wachtwoord, Home, daily volledig (Raad het jaar, met passen, time-out en herladen), eindscherm met XP/level/badge, special met de nieuwe types, klassement Vandaag/Maand/Online, academie (18/10 Opstelling), avatar, badges, statistieken, FAQ; geen horizontale scroll op 375 en 320 px.
- **Online (c./d.):** partijtje met Makelaar/Close-up/Gat, partijtje Snelvuur, derby met Propere handen en Bengaals vuur, herladen midden in een vraag, deellink, online klassement (zero-sum), 403 op alle admin-API's als gewone speler.
- **Niet getest:** Academie met een nieuw type (geen gespeelde dag met die types vóór de testaccounts); Spelersfiche als vraagtype (kwam nergens voor); admin-editors van de nieuwe types en Planning; All-time met inhoud (opent 1/11); top 3-bonus van de dag; daglimiet 1000 met de nieuwe types samen; Google-aanmelding, push, PWA; overige derby-wapens; Azure-instellingen.

Testdata in `voetbalquiz_preview`: accounts `r31admin`, `r31b-ann`, `r31c-pia`, `r31c-leo`; specials 3 "R31 Testspecial", 4 "R31 Tweede", 5 "R31 Gat"; wedstrijden 24–26.
