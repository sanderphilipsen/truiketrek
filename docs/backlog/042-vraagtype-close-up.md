# 042 – Vraagtype "Close-up" (fotoronde)

- **Soort:** feature
- **Status:** bezig
- **Prioriteit:** midden
- **Moeite:** L
- **Aangemaakt:** 2026-10-29
- **Bron:** eigen idee

## Waarom

Alle vraagtypes testen feitenkennis of herkennen een getekend mannetje. Een supporter herkent spelers en stadions ook aan hun gezicht, een kapsel, een tatoeage of een tribune. Dat is een ander soort kennis, en een wazige foto die stap voor stap scherper wordt, levert het "ik zie het, ik zie het!"-moment op.

Tot nu toe vermeden we foto's vanwege de beeldrechten (zie 014, 017 en 027). Daarom gebruiken we enkel vrije foto's van Wikimedia Commons, met de vermelding na de vraag.

## Wat

- Je ziet een heel wazige foto. Om de 7 seconden wordt hij een stap scherper, en na 5 stappen is hij scherp. Je typt de naam van de **speler** of het **stadion**.
- De punten werken zoals bij Mannetje, Wissel en Rugnummer (`QuestionRules.Reveals`, `RevealPoints`): 100 bij de eerste stap, 10 minder per stap, minstens 50, met strafpunten voor een foute naam.
- Na de vraag zie je de hele foto met de vermelding: fotograaf, licentie (bv. CC BY-SA 4.0) en een link naar de Commons-pagina.
- Het type kan in de daily, de mix, specials (tags) en online, net als de andere onthullende types.

### Server-autoriteit

- De client ziet nooit meer dan de huidige stap. De server geeft per stap enkel die wazige versie vrij (vervaagd op de server, nooit met CSS in de browser), via een endpoint dat de stap zelf berekent uit de verstreken tijd (zoals bij een carrièrepad). Een gevraagde stap verder dan de klok geeft niets.
- Foto's hebben een willekeurige id als naam, nooit de naam van de speler of de Commons-bestandsnaam. Ook de metadata van de foto wordt verwijderd.
- De vermelding (die vaak de naam bevat) gaat pas na afloop naar de client.

### Wat is een "degelijke" foto

- De originele foto is minstens 1600 px aan de lange kant, scherp en goed belicht, zonder watermerk.
- **Speler:** het gezicht staat duidelijk en herkenbaar in beeld, liefst in clubshirt of het shirt van de nationale ploeg, uit de periode waarin de speler bekend was. Er is één duidelijke hoofdpersoon. Er staat geen naam of rugnummer met naam leesbaar in beeld.
- **Stadion:** een herkenbaar zicht (tribunes, dak, gevel). Er staat geen grote naam van het stadion of de club leesbaar in beeld.
- Licentie: CC0, publiek domein, CC BY of CC BY-SA. Geen NC (niet-commercieel) of ND (geen bewerkingen), want uitsnijden is een bewerking.

### Inhoud bij de start

Er komen 200 foto's, zowel spelers als stadions. Dezelfde mix als de rest van de app: vooral Belgische en bekende Europese spelers, een deel klassiekers (`era: classic`) en een paar uit het vrouwenvoetbal. De verdeling: 175 spelers en 25 bekende stadions (de grote Belgische en de bekendste Europese, zoals Camp Nou, Anfield en San Siro).

## Opslag (beslissing nodig)

Een foto wordt opgeslagen als één WebP van maximaal 1200 px aan de lange kant (ongeveer 120 kB). De wazige versies per stap maakt de server zelf op vraag, met SkiaSharp (MIT-licentie), en houdt ze in het geheugen bij. Zo staat er maar één bestand per foto op schijf.

| | In de repo (`Data/photos/`) | Azure Blob Storage |
|---|---|---|
| Eenvoud | Gaat mee met de JSON en de deploy, zoals alle andere inhoud. Werkt lokaal zonder iets extra. | Een extra Azure-resource, een connectiestring, lokaal Azurite of een echt account. |
| Grootte | Voor 200 foto's ongeveer 25 MB erbij (de repo is nu 16 MB). Een foto die vervangen wordt, blijft in de git-geschiedenis. | De repo blijft klein. |
| Foto toevoegen | Via de redactie en een deploy, zoals vragen nu. | Kan zonder deploy, maar de vraag zelf staat toch in de JSON. |
| Kosten | Geen. | Enkele centen per maand. |

**Aanbevolen: in de repo.** Het past bij hoe alle inhoud nu werkt (JSON + seeder + deploy), er komt geen infrastructuur bij en 25 MB is goed te dragen. Groeit het naar meer dan ongeveer 1000 foto's, dan verhuizen we ze naar Blob Storage. Alleen `CloseUpPhotos` leest de foto's, dus die verhuis raakt enkel die ene klasse.

## Open vragen

- Is de opslag in de repo goed?

## Aanpak

Zie de skill `nieuw-vraagtype` voor de volledige checklist.

1. **Shared:** `QuestionType.CloseUp`, `CloseUpData(Answer, Aliases, Kind, Photo, Author, License, Source)`, opnemen in `Reveals` en `AnswerIsSubject`. Regel voor de vervaging per stap.
2. **Server:** `CloseUpPhotos` (leest `Data/photos`), een fotoendpoint per vraag en stap met server-side vervaging (SkiaSharp + `SkiaSharp.NativeAssets.Linux.NoDependencies` voor App Service Linux), het seeden van `close-up.json`, de vermelding pas na afloop.
3. **Client:** een scherm met de foto die stap voor stap scherper wordt, en de vermelding in het resultaat.
4. **Admin:** een preview van de 5 stappen en de licentie tonen.
5. **Inhoud:** `speler-redacteur` zoekt de foto's en noteert per foto de Commons-pagina, auteur, en licentie. `inhoud-controleur` controleert de licentie en de kwaliteitseisen. Een script zet de originelen om naar WebP met willekeurige namen en zonder metadata.
6. **Tests:** dat een stap niet vóór de klok vrijkomt, de punten, het lekken van de vermelding en de seeder. Daarna `spelregel-reviewer` en `mobiel-tester`.

## Beslissingen

- 2026-10-29: spelers én stadions; de onthulling door uit te zoomen in 5 stappen; enkel Commons-foto's met een vrije licentie die aan de kwaliteitseisen voldoen; 200 foto's bij de start.
- 2026-10-29: 25 bekende stadions is genoeg, de rest zijn spelers (175).
- 2026-10-29: opslag in de repo. Gebouwd: de server snijdt per stap uit met SkiaSharp en geeft een HMAC-ondertekend adres. Een foto-id is precies 12 willekeurige tekens. Close-up speelt enkel goedgekeurd, en dezelfde speler met een andere foto telt online als spoiler.

## Bekende beperkingen

- Een ondertekend adres hangt niet aan een speler of tijdstip. Wie na zijn poging het adres van de hele foto deelt, geeft anderen de foto; dat is even erg als een screenshot delen.
- De sleutel van de handtekening leeft zolang het proces. Bij meer dan één instantie of een slot-swap moet hij uit de configuratie of Data Protection komen.
- 2026-10-29: na een test in de browser: **vervagen in plaats van inzoomen** (van heel wazig naar scherp in 5 stappen). Het werkt voor spelers én stadions, en het focuspunt per foto valt weg. Er komen ook moeilijkere spelers bij, want de bekende herkent iedereen meteen.
- 2026-10-29: de foto wordt elke **5 seconden** een stap scherper (in plaats van 7), en de punten zakken trager: **5 per stap** (100 → 80) in plaats van 10.
- 2026-10-29: 390 kandidaten gezocht (waarvan 210 moeilijkere spelers) en elk bekeken. **227 goedgekeurd** (208 spelers, waarvan 15 vrouwen, en 19 stadions; moeilijkheid 1–5: 9/30/93/81/14), 163 afgekeurd: vooral een te klein gezicht op wedstrijdfoto's van ver, verder een afgewend gezicht, meerdere personen, een naam op het shirt, een watermerk, een onherkenbaar stadion of een te obscure speler. De foto's nemen 25 MB in.
