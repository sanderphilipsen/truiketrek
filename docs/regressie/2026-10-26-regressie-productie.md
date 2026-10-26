# Regressie vóór productie – Truitje Trek (26 oktober 2026)

Getest op commit `3b5a318` (main), als gepubliceerde Release-versie op http://localhost:5177 met een eigen database (`voetbalquiz_preview`), op gsm-formaat (375 px, steekproef op 320 px).
Vier testers speelden elk een deel door met eigen origins (`a.`–`g.localhost`) en eigen testaccounts; de security-wachter en de spelregel-reviewer reviewden de diff apart. Live staat `deploy/20261025.180620`.

Nieuw sinds de vorige deploy (32 commits): geen XP voor overgeslagen vragen (`3b5a318`), meer tijd per vraag (`11bca9b`), klassement "Speel" gecentreerd (`b307aaf`), seizoenssferen Halloween, verjaardag, Pasen, Sinterklaas, Kerst en Nieuwjaar (`0c5230a`, `3fa6d8b`, `a69c3d2`, `c3be6c6`), Halloween Special "Het Spookhuis" (`dfd9ffe`), Google-login nooit automatisch koppelen (`d9f7530`), snelle winsten daily (`f8489c8`), De Zondag 50 nieuwe artikels (`14053fa`), Home special boven Nieuwe match (`d1b66f9`), pushmeldingen (`12f94d3`), Spelersfiche als vraagtype met peildatum (`50c57be`, `de099a4`), academie als maandkalender (`c608c90`), ledenbeheer (`4ce85af`), Lijst 30 nieuwe vragen (`789d03b`), badges solodagen (`60dc4ee`), deels juist (`2a5fd2a`), CSS opgesplitst (`79ad9ef`), Home clubhuis (`55fd1ad`), Bestuurskamer scorebordstijl (`c663b90`), architectuur fase 0 en 1 (`4e2c6f4`).

## Conclusie

**Klaar voor productie, met twee voorwaarden.** Geen tester of reviewer vond een blokkerend probleem in de code. Kernlus (aanmelden, daily, academie, klassement, beloningen, profiel, online, derby, specials, admin, feedback, meldingen) werkt.

Vóór de deploy:
1. ~~**Azure-instelling `Admins`:** controleer dat elke naam daarin een bestaand account is.~~ Nagekeken op 26/10: in Azure staan `sander` en `sangolan`, en beide accounts bestaan (bevestigd door de beheerder). Geen vangnet in de code toegevoegd; wie later een admin toevoegt, maakt eerst het account aan en zet pas dan de naam in `Admins`.
2. **Bewust beslissen over terugwerkende kracht:** de nieuwe XP-regel en de nieuwe grens van de badge "Op de valreep" (≥ 35 s in plaats van ≥ 25 s) worden over de hele geschiedenis berekend. Bestaande spelers kunnen na de deploy XP, een level of die badge verliezen.

Vóór 31/10:
3. **Het Spookhuis gebruikt review-vragen.** Een getagde vraag in review gaat voor op een goedgekeurde vraag zonder tag (`QuestionPicker.cs:298-300`). Er staan 19 Halloween-vragen in review (snelvuur 7, jaar 5, niet-bij 4, emoji 3; zelf nageteld). Keur ze goed of haal de tag weg; structureel enkel `Approved` toelaten in specials en daily.

| Deel | Oordeel |
|---|---|
| Build, tests, migraties, publish, pakketten | ✅ groen |
| Beveiliging (ledenbeheer, push, Google-fix) | ✅ geen kritieke of hoge bevinding, 2 middel, 5 laag |
| Spelregels | ✅ geen blokkade; Spookhuis vóór 31/10, 2 middel |
| Spelerflows, daily, academie, profiel, klassement | ✅ klaar |
| Online partijtjes en derby | ✅ klaar |
| Admin, specials, ledenbeheer, meldingencentrum | ✅ klaar |
| Seizoenssferen | ✅ klaar, enkel cosmetische punten |

## Automatische controles

- `dotnet test -c Release`: **614 geslaagd, 0 gefaald, 1 overgeslagen** (`PostgresMigrationTests`, geen Docker/Podman voor Testcontainers).
- `dotnet ef migrations has-pending-model-changes`: geen openstaande modelwijzigingen. Nieuwe migraties: `20261026094913_Peildatum` (2× `AddColumn`, nullable) en `20261026121426_PushMeldingen` (`CreateTable`, 2× `AddColumn`, 2× `CreateIndex`). Enkel toevoegingen, geen dataverlies. Beide toegepast op de echte PostgreSQL-database `voetbalquiz_preview` (stand 23/10) bij het opstarten, zonder fouten.
- `dotnet publish -c Release`: slaagt; `GET /api/status` geeft `…+3b5a318…`, `sfeer: null`; `/api/account/options` geeft `{"google":true}`; geen serverfouten bij opstart, migratie en seed.
- `dotnet list package --vulnerable --include-transitive`: niets voor Server en Client (ook niet voor het nieuwe `Lib.Net.Http.WebPush 3.3.1`).

## Beveiliging

Geen kritieke of hoge bevinding. Ledenbeheer staat volledig onder `AdminPolicy`, admins kunnen niet verwijderd of hernoemd worden, verwijderen anonimiseert alle persoonsgegevens. Pushabonnementen nemen `UserId` altijd uit de cookie; de allowlist voor push-endpoints houdt SSRF tegen (getest met o.a. `169.254.169.254`, `fcm.googleapis.com.evil.com`, userinfo-truc). De Google-fix `d9f7530` klopt, geen nieuwe koppelpaden. Alle nieuwe endpoints geven 401 zonder sessie en 403 voor een gewone speler.

Kort na de deploy:
1. **Middel – admin-namen niet gereserveerd bij registreren** (`AccountEndpoints.cs:16-34`, `:118-138`). Zie voorwaarde 1. Fix: `CurrentUser.IsAdminName` controleren in `/register` en `/google/nieuw`.
2. **Middel – sessies blijven tot 30 min geldig** na verwijderen, wachtwoordreset of hernoemen (standaard `ValidationInterval`; `MemberEditService.cs:25-31` vernieuwt de stempel niet). Fix: interval naar 1 minuut en `UpdateSecurityStampAsync` na een wijziging.
3. Laag – een admin kan wachtwoord en e-mail van een andere admin wijzigen (`AdminEndpoints.cs:45-54`, `:62-68`), verwijderen niet.
4. Laag – de speler krijgt geen melding als een admin zijn account wijzigt; privacytekst (`Privacy.razor:103-104`) zegt nog "verwijderen op aanvraag".
5. Laag – push-abonnement wisselt van eigenaar op endpoint alleen (`PushService.cs:61-74`); twee gelijktijdige subscribes geven een 500.
6. Laag – `PushSender.cs:38` volgt redirects; `AllowAutoRedirect = false`.
7. Laag – eenmalig in productie nakijken of er accounts met twee Google-identiteiten zijn uit de periode vóór de fix.

Uit 23/10 nog open: lockout van Google-spelers via foute wachtwoorden, `CookieSecurePolicy.Always` en `UseHsts()`, geen unieke index op `NormalizedEmail`. Punt 4 (bezet e-mailadres) is deels opgelost via ledenbeheer, punt 5 opgelost.

## Spelregels

Gecontroleerd en in orde: Spelersfiche en Lijst lekken geen antwoorden (`NoLeakTests` dekt de fiche), nagespeelde academiedagen tellen niet voor daglimiet, dagwinnaar, maand of XP (met test), alle tijden staan in `GameRules`/`QuestionRules`, deels juist is enkel weergave.

- **Middel – overslaan-commando's tellen als proberen** (`ResultsService.cs:37`, `:119`). `/overslaan` (Kaart), `/volgende` (Counter) en `/getuige` (Detective) zetten `LastGuess`. Op een kaartdag alles overslaan levert tot 150 XP.
- **Middel – terugwerkende kracht** (zie voorwaarde 2): `ProgressService.cs:264-265` en `ResultsService.cs:163-166`.
- Laag – academie verraadt nog dat de daily van vandaag een antwoord deelt met een gespeelde dag (`TrainingService.cs:141`, `:165`, revanche `:106`).
- Laag – dezelfde speler kan via Spelersfiche en een ander type op één dag of online naast de daily komen (`QuestionPicker.cs:125-133`, `:290-294`).
- Laag – het eindscherm van de daily verbruikt de "▲ N plaatsen" van Home (`Daily.razor:97`).
- Laag – peildatum in admin op toesteldatum (`AdminSpeler.razor:135`, `AdminVraag.razor:308`).
- Laag – getallen buiten Shared (`ProgressService.cs:274-276`, TrainingBoard `Rank <= 3`, `QuestionDisplay.cs:54`); nieuwe badges zonder tests.
- Operationeel – 259 vragen en 32 spelers hebben peildatum 26/10/2026 en vallen rond 23/02/2027 tegelijk weg (`MaxAgeDays = 120`). Plan het nakijken ruim vooraf.

## Beslissen

- **Een vraag stopt wie het scherm verlaat** (sinds `ddcccfa`, al live sinds 25/10). Herladen, tab wisselen, schermvergrendeling of even naar een andere app gaan geeft "Gepast", +0. Er staat een waarschuwing onder de vraag, maar een netwerkhapering of een binnenkomend bericht kost nu de vraag. Online loopt de klok na herladen wel gewoon door.
- **Badges zonder iets te proberen:** een volledig gepaste daily geeft "Aftrap" en een reeksdag; een volledig gepaste derby geeft "Online debuut". XP is correct 0.

## 🟡 Klein: kan na de release

**Spelerflows (nieuw)**
- Na een gok wordt het antwoordveld niet meteen geleegd: wie snel verder typt, plakt de tekst aan de vorige gok ("'NopeMichael Ballack' is fout (−5)").
- Academie, samenvatting `/academie/poging/{id}` en dagklassement: "0 / 4 juist" terwijl een vraag deels juist is; voorstel "0 juist · 1 deels".
- Profiel: schakelaar "Herinnering voor de daily" blijft aan en klikbaar als de browser meldingen blokkeert.
- Academie-kalender: grijze rand bij speelbare dagen staat niet in de legenda.
- Inlogscherm zegt "in je Spelersfiche", de FAQ "in Instellingen".

**Online en derby (nieuw)**
- Derby-rapport, Trump booster: "−87" naast de winnaar (verlies van het slachtoffer); andere wapens tonen geen getal.
- Afgelopen wedstrijd als niet-deelnemer: "al begonnen" in plaats van "afgelopen", plus een 400 in de console.
- Een gelijkspel zonder pogingen toont geen uitleg waarom er geen XP is.

**Admin (nieuw)**
- De voorraadtelling en de voorraadwaarschuwingen tellen verouderde inhoud mee (`StockAlertService.cs:51-54`), terwijl `QuestionPicker` die niet meer kiest. Waarschuwingen kunnen te laat komen.
- Ledenbeheer: "Opgeslagen." blijft staan naast het tijdelijke wachtwoord (`AdminLeden.razor:194-202`).
- Spelersfiche-editor: labels "Speler" en "Ook goed als antwoord" niet gelijk uitgelijnd op 375 px.
- "1 spelers", "1 deelnemer(s)"; screenreadertekst "Juist!."; verouderd-waarschuwing wrapt op 4 regels in de spelerslijst; e-mailadressen breken midden in het woord.
- Mogelijk: Enter in het bronveld van de vraageditor voegt geen bron toe (niet zeker, geautomatiseerde invoer).

**Seizoenssferen (nieuw)**
- Halloween: de maan (`sfeer.css` rond r. 150) ligt achter de tabbalk; "Online" in het klassement is daardoor nauwelijks leesbaar.
- Pasen: ondertitel van "Nieuwe match" 3,9:1 contrast (`--pitch-2` = #2f7a3e, `home.css:60`).
- Kerst: de slee bedekt een paar seconden de paginatitel en op Home de bel en avatar.
- De terugknop `.page-back` (`koppen.css:5-9`) blijft groen in Halloween en Sinterklaas.
- Sinterklaas: schoen bijna onzichtbaar; Pasen: eitjes achter kleine knoppen.
- Laadscherm toont op een sferendag nog de groene kleur tot Blazor geladen is (kleurflits).
- Profiel op 320 px: een gebruikersnaam van 14 tekens loopt uit de heldkaart (`scrollWidth` 326), ook zonder sfeer.

**Al gekend en nog zo**
- Koppelteken breekt namen ("r26b-" / "ann"); Home-chips 32 px; klassement-tabs 37 px; admin-tikdoelen onder 44 px.
- Anonieme 401 op `/api/account/me`.

**Opgelost sinds 23/10**
- `/online/99999` toont geen eeuwige laadindicator meer.
- Na een walk-over krijgt de blijvende speler een popup (+25 XP) met uitleg.
- "1 speler speelde die dag".
- "Opslaan en goedkeuren" en "+ Speler toevoegen" leesbaar; geen horizontale scroll meer in de spelereditor; zoekbalk spelers filtert live.

## Dekking

- **Spelerflows:** registreren (dubbele naam, kort wachtwoord), af- en aanmelden, fout wachtwoord, wachtwoord vergeten en wijzigen, avatar, statistieken, level; daily volledig, half overgeslagen (+185 XP, enkel de 5 geprobeerde vragen geteld) en volledig overgeslagen (0 XP); herladen en tab wisselen; timers per type; speluitleg vóór de eerste vraag; eindscherm daily en terug naar Home; special boven Nieuwe match; klassement Vandaag/Maand/Online en de gecentreerde "Speel"; academie-kalender met onderblad, nagespeeld op 25/10 (De Zondag) en 18/10 (Opstelling) in het dagklassement; FAQ, privacy, voorwaarden; verwijderaanvraag. 320 px zonder horizontale scroll op Home, Klassement, Academie, Prijzenkast, FAQ, Spelersfiche, VAR.
- **Online:** lobby (aanmaken, aanschuiven, deellink, anoniem via `?terug=`, opheffen, verlaten, volzet, gestarte en onbestaande wedstrijd); 5 wedstrijden met alle 14 online types; zege, verlies, gelijkspel, walk-over, alles laten aflopen; herladen midden in een vraag zonder dubbele punten; 2 derby's met wapenstilstand, Rode kaart, Bengaals vuur, Verlenging, Gokchinees, Wissel en Trump; online klassement.
- **Admin:** dashboard; spelers zoeken, openen, toevoegen, opslaan, goedkeuren, afwijzen; alle 15 vraageditors; peildatum en "verouderd"; planning (mix, type uit/aan); Spookhuis uit sjabloon aanmaken, bewerken, vergrendeld na spelen, gespeeld door 3 spelers, top 3 op Home; ledenbeheer (hernoemen, e-mail, reset, verwijderen, validaties); releasenota's met linkvalidatie; feedback heen en terug; 401/403 op alle admin-API's.
- **Seizoenssferen:** alle zes geforceerd op een aparte instantie (`voetbalquiz-halloween` en een tijdelijke start op 5220), op 375 en 320 px, met contrastmeting; op een gewone dag niets zichtbaar.
- **Niet getest:** echte Google-aanmelding en echte pushlevering; de PushPrompt-kaart (browser stond op "geblokkeerd"); Spelersfiche en Lijst in de daily (kwamen vandaag niet voor; Spelersfiche wel online); Propere handen en de "dubbel"-uitkomst van Gokchinees; voorraadwaarschuwingen bij een nieuwe daily; releasenota uit `release-note.json` bij herstart; special verwijderen en sjabloon "Eigen special"; hernoemen van een lid dat aangemeld is; "minder beweging" in de browser; de Azure-instellingen (`Admins`, `Push__*`, HTTPS Only) en de Google Cloud Console.

Testdata in `voetbalquiz_preview`: accounts `r26a-eva`, `r26a-ben`, `r26a-weg` (verwijderaanvraag), `r26b-ann`, `r26b-bram`, `r26b-cas`, `r26b-dre`, `regadmin`, `r26c-pia2`, `r26c-leo`, `r26c-tim` (verwijderd), `secrev-test1`; special 2 "R26c Spookhuis (bewerkt)"; wedstrijden 17–23; speler 389 "R26c Testspeler" (afgewezen); Lijst-vraag 2496 "R26c testlijst" (goedgekeurd, verouderd); feedback 2 "r26c testmelding". In `voetbalquiz_halloween`: een wachtend partijtje van `proefhalloween` en de daily op vraag 4.

Tip voor een volgende ronde: de testers deelden één browserpaneel en namen elkaars tabs soms over. Geef elke tester een eigen origin en laat ze enkel eigen tabs gebruiken. De launch-configuratie `voetbalquiz-published` publiceert nu via `--artifacts-path`, zodat een draaiende server de build niet meer blokkeert.
