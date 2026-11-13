# Regressie vóór productie – Truitje Trek (13 november 2026)

Getest op commit `2927755` (main), als gepubliceerde Release-versie op http://localhost:5177 met een eigen database (`voetbalquiz_preview`), op gsm-formaat (375 px, steekproef op 320 px).
Drie testers speelden elk een deel door met een eigen origin (`a.`–`f.localhost`) en eigen testaccounts; de spelregel-reviewer, de security-wachter en de pakket-wachter keken apart naar de diff en de pakketten. Live staat `deploy/20261104.112347` (`b273d5a`).

Nieuw sinds de vorige deploy (10 commits): De Weegschaal en Eindstand (`eb5dd16`, `d4a7432`), De Groepschat (`396f690`, `8c1a7e9`), Koppelen als dag van 4 rondes (`1c433ab`), klassement terugbladeren per dag, ballen als bekers en vaantjes (`c3a0359`), bal als trofee en dagklassement wissel 50/50 (`ba7e7db`), Home rustiger met maandstand, bijna-badge en XP-ring (`2927755`), en inhoud: 60 JPL-spelers (`69ce704`). Geen migraties.

## Conclusie

**Klaar voor productie.** De ene voorwaarde (hieronder) is dezelfde dag opgelost: drie inhoud-controleurs keken alle 150 chats na tegen bronnen; 6 feitfouten verbeterd (o.a. Mechelen heeft 4 landstitels, Kortrijk-Lommel samen 5-2, Cools scoorde tegen KuPS, Van Basten 54'), 8 onbevestigde details geschrapt, 26 bijnamen in de uitleg gelijkgezet met de afzender, en alle 150 op `approved` gezet (848 tests groen). De vier nieuwe types werken in een special en (behalve Koppelen, bewust) online. De kernlus, het klassement, de prijzenkast, online en de toegang tot admin werken. Er lekt geen antwoord vóór het antwoorden.

Vóór de deploy:
1. **De Groepschat speelt niet-nagekeken inhoud.** Alle 150 chats in `groepschat.json` staan op `review`, en Groepschat staat niet in `ApprovedOnly` (`QuestionPicker.cs:520-521`), in tegenstelling tot Eindstand en Weegschaal. Een nieuw type staat standaard aan, dus vanaf de uitrol komen die chats in partijtjes, specials en (via de terugvalmix) de daily. Testers kregen ze zowel online (match 27) als in special 6. Veel notities zeggen zelf "niet hard bevestigd". Ofwel de chats eerst nakijken (inhoud-controleur) en goedkeuren, ofwel Groepschat toevoegen aan `ApprovedOnly` (het type speelt dan niet tot er goedgekeurde chats zijn), met een test.

| Deel | Oordeel |
|---|---|
| Build, tests, migraties, publish | ✅ groen |
| Pakketten | ⚠️ 1 hoog advies, raakt productie niet |
| Beveiliging | ✅ geen blokkade; 3 laag, 1 info |
| Spelregels | ❌ 1 blokkerend (Groepschat-inhoud); 1 middel |
| Nieuwe types (Weegschaal, Eindstand, Groepschat, Koppelen) in een special | ✅ klaar |
| Kernlus, Home, klassement, prijzenkast, academie | ✅ klaar |
| Online partijtjes, derby, toegang admin | ✅ klaar |

## Automatische controles

- `dotnet test -c Release`: **848 geslaagd, 0 gefaald, 0 overgeslagen** (ook `PostgresMigrationTests`, Podman draaide).
- `dotnet ef migrations has-pending-model-changes`: geen openstaande modelwijzigingen; geen nieuwe migraties sinds de vorige deploy.
- `dotnet publish -c Release`: slaagt; `GET /api/status` geeft `…+2927755…`; geen serverfouten bij opstart en seed.
- `dotnet list package --vulnerable --include-transitive`: **`Microsoft.AspNetCore.Components.WebAssembly.Server` 10.0.13, hoog** (GHSA-g27p-qf6j-c96c, CVSS 8.8, opgelost in 10.0.14). Het lek zit in de debug proxy, die enkel in Development draait (`Program.cs:140-142`), dus geen risico voor productie; wel voor wie lokaal debugt. Op 31/10 nog niet gemeld (versiebereik pas op 3/11 rechtgezet).

## Pakketten

Kort na de deploy, als aparte stap: de hele `Microsoft.AspNetCore.*`/`Microsoft.EntityFrameworkCore.*`-familie en `dotnet-ef` van 10.0.13 naar 10.0.15 (nieuwste .NET 10-patch), met build, tests en controle op modelwijzigingen. Nakijken of Azure App Service de runtime 10.0.15 draait (securityrelease, 16 CVE's in de runtime zelf). Later: `xunit` 2.9.3 is "legacy" (xunit.v3), SkiaSharp 4.154 → 4.156.

## Beveiliging

Geen lekken vóór het antwoorden (Koppelen zonder paren, Weegschaal zonder waarden, Groepschat zonder ploeg/feit/wie, Eindstand zonder gat), geen dubbele inzendingen, geen `MarkupString` in de nieuwe componenten, admin-endpoints ongewijzigd en 403/401 voor gewone of anonieme spelers (12 GET's, 8 POST's, 2 DELETE's getest). Terugbladeren: ongeldige datum 400, toekomst 400, ver verleden een leeg bord.

1. Laag – Home vraagt nu bij elk bezoek het maandklassement op (`MonthRankingService.cs:15`), zonder cache of rate limiting. Lopende maand kort cachen.
2. Laag – `/api/leaderboard/day/{date}` zonder cache (`QuizEndpoints.cs:45-48`); afgesloten dagen cachen of een rate limiter op `/api/leaderboard`.
3. Laag – Eindstand en Groepschat zijn met een script te brute-forcen tot "juist" met 0 punten (tot 40 gokken, `AttemptFlow.cs:73`); telt mee voor Scherpschutter. Bestond al bij Het Gat. `Correct` enkel bij `Points > 0`, of minder gokken per type.
4. Info – Groepschat-validatie begrenst enkel de berichttekst (`Groepschatten.cs:23-87`); alleen admins, geen XSS. Testadmins `weegadmin` en `proefgroepschat` staan in `.claude/launch.json` (publieke repo): niet in de Azure-`Admins` zetten.

## Spelregels

In orde: punten en tijd op de server, dagbudget ≤ 1000 (Koppelen 4×250, Weegschaal 34+33+33), Koppelen online uitgesloten (`Alone`), latere inhoudswijzigingen opgevangen (Weegschaal en Koppelen bewaren keuzes, Eindstand blokkeert een gewijzigde volgorde na spelen), terugbladeren en bijna-badge tonen niets extra over andere spelers.

- **Blokkerend – Groepschat speelt review-inhoud**, zie voorwaarde 1. Ontbrekende test: picker neemt bij Groepschat enkel goedgekeurde items.
- **Middel – De Weegschaal geeft de volgende weegschaal vrij terwijl de klok stilstaat.** Na een tik bevat de response meteen de namen van de volgende weegschaal (`Weegschalen.cs:165`), maar de tijd daarop telt pas 2,5 s later (`Weegschalen.cs:143`). Een script of aangepaste client krijgt zo per vraag 2× 2,5 s gratis denktijd. Door de tester bevestigd in de netwerkrespons. `Current` pas na de pauze vrijgeven, of een tik binnen de pauze niet als snelst tellen; test toevoegen.
- Laag – typindicator van de Groepschat herrekent de tijdslimiet op de client zonder `MinSeconds` en met een magic `+ 1` (`QuestionPlay.razor`, `ChatTyping`); `ChatWeergave.cs:538` magic `20`.
- Laag – `SpoilerNames` (`QuestionEngine.cs:609-625`) kent Groepschat en Eindstand niet: online kan een andere chat van dezelfde ploeg als de daily opduiken.
- Laag – dagklassement toont maar één special per dag (`Klassement.razor`, `day.Specials.Take(1)`); Home ook (special 7 enkel via de URL).

## Beslissen

- **Bijna-badge na dag 1:** na de eerste daily toont Home "Bijna: Op dreef 1/7". Level 1 en rating 1000 tellen terecht niet, maar een reeks van 1 dag wel.
- **Koppelen: tijd op toont "Gepast. Alle lijnen verkeerd."** De server krijgt een gok en antwoordt `timedOut:false`; bij Weegschaal en Groepschat staat terecht "Tijd is om!".
- **Herladen stopt de vraag en toont "Gepast"** (Eindstand, Weegschaal, Koppelen, daily). Bestaand gedrag en zo aangekondigd, maar een toevallige F5 kost de hele vraag.
- **XP bij een Koppelen-special:** "Gespeelde vragen +70" bij 4 rondes, net als bij een special van 10 vragen; "Volledige dagen +50" ook voor een tweede special op dezelfde dag.
- **Academie:** knop "Spelen" zegt "Je komt in het klassement van die dag", terwijl de kop "telt niet mee" zegt (al gemeld op 31/10).
- **Prijzenkast `gouden-test`:** Statistieken toont 3 Gouden Ballen, de spelerspagina "Nog geen bekers". Waarschijnlijk geseede testdata; nakijken of het in echte data kan.

## 🟡 Klein: kan na de release

**Nieuwe types**
- Admin-editor van de vier types: de checklist toont "✓ Inhoud volledig" bij inhoudelijk ongeldige JSON (bv. Eindstand zonder lokkers, Koppelen met 3 paren). De server weigert die bij het opslaan wel (`AdminService.cs:308-311`), maar de fout komt pas dan.
- Koppelen op 320 px: rechterkolom 99 px, woorden breken midden in ("Juve/ntus", "New/castl/e").
- Eindstand: een ploeg intypen die al zichtbaar in de tabel staat, kost −5.
- Koppelen-special: titel flitst "Vraag 1 / 10" vóór "Vraag 1 / 4".
- Online: "Niemand scoorde" naast "Plaats 1 van 2".

**Kernlus en online**
- Terugbladeren via `?dag=`: toekomst wordt "Vandaag" maar de URL blijft; 0001-01-01 toont "Maandag 1 januari 1" (de knoppen stoppen wel netjes bij de eerste dag).
- Legenda maandklassement "Top 3: een gouden, zilveren of bronzen bal" met een groen vierkantje als marker.
- Academie-kalender: dagen vóór de registratie zien eruit als gespeeld.
- Online: de naam uit het formulier ("Zondagsvoetbal bij …") wordt niet altijd overgenomen; de match heet dan "…'s kleedkamer".
- Derby: na een afgelopen vraag blijft "Tik op een tegenstander hierboven / Annuleer" staan als het wapen niet gebruikt werd.
- Decoratieve `pitch-fx`/`pf-beam` maken `documentElement.scrollWidth` breder dan het scherm; geen zichtbare scroll.

**Al gekend en nog zo**
- Kleine tikdoelen op Home vóór de daily ("wees de eerste vandaag", "start je reeks": 32 px hoog).
- Console: `<link rel=preload> has an invalid href value`; anonieme 401 op `/api/account/me`.

## Dekking

- **Nieuwe types (e./f.):** special 6 (Eindstand, Weegschaal, Groepschat, 10 vragen) en special 7 (Koppelen, 4 rondes): juist, fout, deels, keuzes, passen, tijd op, herladen, eindscherm, netwerkrespons op lekken; admin-editors van de vier types openen en ongewijzigd bewaren; 320 px voor Eindstand en Koppelen.
- **Kernlus (b.):** registreren, aan- en afmelden, fout wachtwoord, Home vóór en na de daily, daily volledig (emoji, met passen, tijd op en herladen), eindscherm met XP/badge, klassement Dag/Maand/Online/All-time met terugbladeren en `?dag=`, prijzenkast met trofeeën en vaantjes, spelersfiche, academie, FAQ; geen horizontale scroll op 375 en 320 px.
- **Online (c./d.):** partijtje met Eindstand, Weegschaal en Groepschat, partijtje Snelvuur, derby met Propere handen en Bengaals vuur, deellink, herladen midden in een vraag, online klassement, admin-API's als gewone en anonieme speler.
- **Niet getest:** Weegschaal en Groepschat op 320 px; online met 3 of 4 spelers; overige derby-wapens; donkere modus; Gouden Bal-strook (geen aankondiging op 13/11) en meldingenvraag (meldingen geweigerd in de browser); "wissel 50/50" in het dagklassement (niet teruggevonden in de UI); overige admin-schermen; feitelijke juistheid van de inhoud (o.a. de Groepschat-chats en "Welk land won het WK 2026?"); Azure-instellingen en de runtimeversie op App Service.

Testdata in `voetbalquiz_preview`: accounts `r13admin` (admin via `Admins__2`, enkel voor deze test), `r13a-ann`, `r13b-bo`, `r13c-pia`, `r13d-leo`, `r13f-ann`; specials 6 "R13 Nieuwe types A" en 7 "R13 Nieuwe types B Koppelen"; wedstrijden 27–29. Het bestaande account `regadmin` (uit de regressie van 26/10) heeft een onbekend wachtwoord en is niet aangeraakt.
