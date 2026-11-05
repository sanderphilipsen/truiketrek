# 050 – Vraagtype "De Groepschat": welke ploeg is dit?

- **Soort:** feature
- **Status:** klaar (afgestemd 2026-11-05)
- **Prioriteit:** midden
- **Moeite:** M (bouw M: hergebruikt de onthul-logica), inhoud L (150 chats, elke chat is handwerk)
- **Aangemaakt:** 2026-11-04
- **Bron:** out-of-the-box-brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

Je leest mee in een verzonnen groepschat van een ploeg en moet uit de berichten afleiden welke ploeg het is. Het is een verhaal in plaats van een rijtje tips: grappig, herkenbaar en makkelijk om te delen ("haha, kijk deze"). Het past bij de humor van de app en geen andere voetbalquiz heeft deze vorm.

## Wat

- Het scherm ziet eruit als een chat-app. Bovenaan staat een groepsnaam die nog niets verraadt (bv. "⚽ De mannen 🏆") en de vaste melding *"Gespeelde chat. De hints kloppen, de berichten zijn verzonnen."*
- De berichten verschijnen één voor één, telkens eerst met "De Lange typt...". Elk nieuw bericht maakt het duidelijker, maar levert minder punten op.
- Je typt op elk moment de **ploeg**, net zoals bij Carrièrepad of Wissel. Een fout antwoord kost strafpunten, en daarna mag je verder raden.
- Na het antwoord (of als de tijd om is) volgt de **onthulling**:
  - de groepsnaam verandert in de echte ploeg met het seizoen of toernooi ("🇧🇪 Rode Duivels – WK 2018");
  - onder elk bericht staat in een klein grijs regeltje welk feit erachter zit ("Tegen Japan stonden we 0-2 achter en wonnen we nog met 3-2");
  - bij een bijnaam staat erbij wie erachter zit ("De Lange = Thibaut Courtois, 1,99 m").

### Zo hoort het in de app: een onthullend type

De Groepschat is een nieuw lid van de familie "stap voor stap onthullen" (`QuestionRules.Reveals`: Carrièrepad, Wissel, Rugnummer, Mannetje, Kluts, Close-up). Daardoor zijn er nauwelijks nieuwe spelregels nodig:

| Regel | Beslist | Bestaande regel |
|---|---|---|
| Berichten per chat | **6** (vast, zodat het puntenverloop voor elke chat gelijk is) | zoals de stappen bij de andere types |
| Tijd per bericht | **6 s** (eerst 8 s; na het testen sneller, beslist op 05/11) | `RevealStepSeconds` = 7 |
| Na het laatste bericht | nog 10 s | `RevealExtraSeconds` |
| Punten | 100 bij bericht 1, 10 minder per bericht, 50 bij bericht 6 | `RevealPoints` |
| Fout antwoord | −5 per fout | `GameRules.WrongGuessPenalty` |
| Juiste antwoorden | naam van de ploeg met aliassen ("Club", "Club Brugge", "Brugge"; "Rode Duivels", "België") | aliassen zoals bij Eindstand en Het Gat |
| Per dag | 10 × 100 = 1000 | daglimiet |
| Vrouwenvoetbal | Red Flames en vrouwenclubs mogen, hoogstens 1 per daily | `MaxVrouwenPerDay` |

Een vraag duurt zo hoogstens 6 × 6 + 10 = 46 seconden.

**Server-autoriteit:** de client krijgt bij de start enkel de melding en het eerste bericht. De volgende berichten komen pas binnen als de klok van de server ze vrijgeeft, zoals bij de onthullende types. Het antwoord, de feiten en wie achter een bijnaam zit, krijgt de client pas bij het resultaat.

### Opbouw van een chat

Elke chat gaat **van vaag naar duidelijk**, zodat wie het snel ziet, ook echt beloond wordt:

1. **Sfeer** (bv. reizen, weer, kleedkamer): past bij veel ploegen.
2. **Een eerste feit** dat het speelveld verkleint (competitie, land, periode).
3. **Een feit** dat alleen echte kenners plaatsen.
4. **Een bekende uitslag of anekdote.**
5. **Bijna weggegeven** (stadion, rivaal, een bekende bijnaam).
6. **Weggever** voor wie het echt niet weet (stadion, regio, een bekend moment), maar **nooit de naam zelf**: de speler moet de ploeg altijd zelf invullen.

### Afzenders: bijnamen en rollen

De afzenders zijn de spelers en de staf van die ploeg, aangesproken met een **bijnaam** zoals in een echte kleedkamer. Daar zit veel van de humor en ook een deel van de puzzel.

- **Twee soorten bijnamen:**
  - **Echte, bekende bijnamen** ("Rom" voor Romelu Lukaku, "Vince the Prince" voor Vincent Kompany; een echte bijnaam heeft een bron). Die verraden veel en horen daarom pas in **bericht 5 of 6**.
  - **Verzonnen kleedkamerbijnamen** op basis van een uiterlijk kenmerk, een gewoonte of een bekend moment ("De Lange" voor een keeper van 1,99 m, "Krullen", "Baard", "Mister Panenka", "De Vleugel"). Die mogen overal, op voorwaarde dat ze niet meteen te herleiden zijn. De schrijver mag hier creatief zijn.
- **Rollen** ("Trainer", "Kitman", "Kinesist", "Voorzitter") mogen er ook tussen staan, vooral voor de staf.
- **Vriendelijk, nooit spottend:** een bijnaam over een uiterlijk kenmerk is iets waar de speler zelf om kan lachen (lengte, haar, baard, snelheid). Dus niets over gewicht, huidskleur, afkomst, een handicap of iets anders kwetsends.
- **Wat een bijnaam zegt, is onschuldig:** omdat de afzender herkenbaar is, zeggen de berichten alleen dingen die met de gekende feiten te maken hebben (uitslagen, goals, reizen, vieringen). Er staan geen meningen of uitspraken in die kunnen klinken alsof de speler ze echt zei: geen kritiek op ploeggenoten, trainers, scheidsrechters of andere clubs, en niets over politiek of geld.
- Bij de onthulling staat bij elke bijnaam wie erachter zit, zodat het ook een leermoment is.

### Voorbeeld (Rode Duivels, WK 2018)

> **⚽ De mannen 🏆**
> *Gespeelde chat. De hints kloppen, de berichten zijn verzonnen.*
>
> 1. **Kitman:** Valiezen voor Rusland klaar? Zeven weken weg, neem genoeg sokken mee 🧦
>   *(Het WK 2018 werd gespeeld in Rusland.)*
> 2. **Nummer 10:** 8 goals in twee groepsmatchen, ik zeg nu al dat het een goed toernooi wordt 😎
>   *(België won met 3-0 van Panama en met 5-2 van Tunesië.)*
> 3. **Trainer:** Jongens, 0-2 achter staan en dan nog winnen in de laatste minuut. Ik kan niet meer 😅
>   *(In de achtste finale werd 0-2 tegen Japan nog 3-2, met een counter in de laatste minuut.)*
> 4. **De Lange:** Brazilië naar huis gestuurd. Kazan, ik zal je nooit vergeten 🙏
>   *(Kwartfinale in Kazan: België won met 2-1 van Brazilië. De Lange = Thibaut Courtois, 1,99 m.)*
> 5. **Vince the Prince:** Halve finale verloren, maar de bronzen medaille tegen Engeland pakken we nog 🥉
>   *(Na de nederlaag tegen Frankrijk won België de kleine finale met 2-0 van Engeland. Vince the Prince = Vincent Kompany.)*
> 6. **Rom:** Derde van de wereld. Beste prestatie ooit van ons land 🇧🇪
>   *(Nooit eerder eindigde België hoger dan vierde op een WK. Rom = Romelu Lukaku.)*
>
> **Antwoord:** Rode Duivels (België), WK 2018.

*(Dit is een voorbeeld van de vorm. De echte chats gaan nog langs `inhoud-controleur`.)*

### Data (`groepschat.json`)

```json
{
  "group": "⚽ De mannen 🏆",
  "answer": "België",
  "aliases": ["Rode Duivels", "Belgie"],
  "season": "WK 2018",
  "reveal": "🇧🇪 Rode Duivels – WK 2018",
  "messages": [
    { "sender": "Kitman", "text": "Valiezen voor Rusland klaar? …", "fact": "Het WK 2018 werd gespeeld in Rusland." },
    { "sender": "De Lange", "who": "Thibaut Courtois", "nickname": "verzonnen", "text": "…", "fact": "…" },
    { "sender": "Rom", "who": "Romelu Lukaku", "nickname": "echt", "text": "…", "fact": "…" }
  ],
  "difficulty": 2,
  "status": "review",
  "sources": ["…"],
  "tags": ["rode-duivels", "wk"],
  "checkedAt": "2026-11-05"
}
```

- `messages`: altijd precies 6 (de seeder weigert een andere lengte).
- `sender`: een bijnaam of een rol. `who` (wie erachter zit) is verplicht bij een bijnaam en leeg bij een rol.
- `nickname`: `echt` of `verzonnen`. De seeder weigert een echte bijnaam in bericht 1–4.
- `fact`: de uitleg bij de onthulling en de reden waarom een bericht mag bestaan. Geen bericht zonder feit.
- De avatar en de kleur van de bubbel volgen uit de afzender (vaste kleur per afzender binnen één chat).

### Huisregels voor de inhoud

- **Elke hint berust op een feit** met een bron: een uitslag, een transfer, een stadion, een bekende blessure, een anekdote die in de pers stond.
- **De berichten zijn zichtbaar verzonnen** (vaste melding bovenaan).
- **Bijnamen volgens de regels hierboven:** vriendelijk, echte bijnamen pas vanaf bericht 5, en onschuldige inhoud.
- **Alleen afgesloten seizoenen en toernooien**, minstens één jaar geleden. Over het lopende seizoen gaat het niet.
- **Kleedkamerbijnamen mogen kort en direct** ("Kale", "Klenne", "Luide", "Trage"): uiterlijk, karakter en gewoontes.
- **Lichte privé-weetjes mogen**, als ze publiek bekend zijn (in interviews, op sociale media of in de pers, met een bron) en de speler er zelf om zou lachen: een hobby, een huisdier, een lievelingsgerecht, tatoeages, een opvallende auto.
- **Ook luchtig en publiek bekend** (met een bron):
  - **Relaties:** een partner die een bekende sporter is, of een viering voor een partner. Geen roddels, breuken of ontrouw.
  - **Kinderen:** een viering na een geboorte, of een bekend groot gezin. Kinderen nooit bij naam en nooit als mikpunt van een grap.
  - **Geld:** transferbedragen, een recordtransfer, een bekende dure auto. Geen salarissen of schulden, en niemand afschilderen als hebberig.
- **Nooit, ook niet als grap:** huidskleur, afkomst, een handicap, gewicht, gezondheid (behalve bekende sportblessures), gerechtelijke zaken, religie, politiek, of spot met supporters of andere clubs die over de grens gaat.
- **De naam van de ploeg en de aliassen (ook een clubbijnaam zoals "Essevee" of "Rouches") staan in geen enkel bericht en niet in de groepsnaam.** Een stad of gemeente die in de clubnaam zit, telt ook als naam. Het stadion, de clubkleuren en een vlag mogen pas in bericht 5 en 6.

## Beslissingen (2026-11-05)

| # | Vraag | Beslist |
|---|---|---|
| 1 | Clubs of ook nationale ploegen? | **Allebei.** Het antwoord is altijd de ploeg, en het toernooi of seizoen staat in de onthulling. |
| 2 | Ploeg én seizoen raden? | **Alleen de ploeg.** Het seizoen verschijnt in de onthulling. |
| 3 | Berichten automatisch of op tikken? | **Automatisch**, zoals alle onthullende types. Bij "minder beweging" valt de "typt..."-animatie weg. |
| 4 | Waar speelt het? | **Meteen in de mix** van de daily en in specials. Nog geen eigen dag. |
| 5 | Online? | **In fase 2.** Het type werkt zoals Carrièrepad, dus er is geen eigen flow nodig. |
| 6 | Deelknop? | **Later**, als apart klein item. |
| 7 | Juridisch en smaak? | De melding, alleen afgesloten seizoenen en de regels voor bijnamen. Elke chat gaat langs `inhoud-controleur`. |
| 8 | Aantal berichten | **6** per chat, 6 seconden per bericht (eerst 8, versneld op 05/11). |
| 9 | Startvoorraad | **150 chats** (verhoogd van 100 op 2026-11-05): 75 Belgische clubs (ook kleinere en historische), 38 Rode Duivels, Red Flames en Belgische vrouwenclubs, 37 buitenlandse clubs en nationale ploegen. |
| 10 | Vrouwenvoetbal | **Ja**: Red Flames en vrouwenclubs, hoogstens 1 per daily. |
| 11 | Afzenders | **Bijnamen** (echte en verzonnen), aangevuld met rollen voor de staf. |
| 12 | Echte interactie (05/11, na het testen) | **6 berichten die op elkaar reageren**, geen beurten van meerdere berichten. Minstens 3 berichten antwoorden op een ander (`replyTo` geeft een citaat zoals in WhatsApp, of een `@vermelding`), minstens 2 krijgen emoji-`reactions` ({"😂": 4}, hoogstens 3 soorten). Een `@` naar een echte bijnaam mag pas vanaf bericht 5. |
| 13 | Onthulling | Een **systeembericht** onderaan: "Rom heeft de groepsnaam gewijzigd in 🇧🇪 Rode Duivels – WK 2018". |
| 14 | Variatie | De eerste versie was te eentonig (Kitman opende 111 van de 150 chats, bijna elk bericht draaide rond "Mijn ..."). Per 30 chats: Kitman hoogstens 3 keer, Trainer 8, Voorzitter 5, een andere rol 6; elke chat opent met een andere afzender dan de vorige; hoogstens één "mijn" per chat; elk soort grap één keer; wisselende vormen (vraag en antwoord, plagen, misverstand, weddenschap, peiling, verkeerde groep, spraakbericht). |

## Aanpak

Volg de skill `nieuw-vraagtype`.

- **Shared:** `QuestionType.Groepschat`, toevoegen aan `Reveals` en `AnswerIsSubject`, `GroepschatMessages` = 6, `GroepschatStepSeconds` = 6 en `GroepschatRealNicknameFrom` = 5 in `QuestionRules`, `GroepschatData` (group, answer, aliases, season, reveal, messages), een DTO per bericht (afzender, tekst) en een resultaat-DTO met de onthulling, de feiten en wie achter een bijnaam zit.
- **Server:** seeder met validatie (6 berichten, `fact` verplicht, `who` bij een bijnaam, geen echte bijnaam vóór bericht 5, antwoord en aliassen in geen enkel bericht en niet in de groepsnaam), picker, berichten vrijgeven via de bestaande onthul-klok, beoordeling met aliassen, en velden in het admin-paneel.
- **Client:** chatscherm met bubbels per afzender, "typt..."-indicator, automatisch scrollen, onthulling met feitregels en de namen achter de bijnamen (`ux-designer`, `animatie-bouwer`, en daarna `mobiel-tester` op 375 px).
- **Inhoud:** `speler-redacteur` schrijft de 150 chats in batches, met een bron per bericht. `inhoud-controleur` controleert de feiten, de bijnamen en de huisregels, en `moeilijkheid-inschatter` zet de sterren. Pas in de mix zodra er minstens 30 goedgekeurd zijn, zodat er niet elke dag dezelfde chats terugkomen.
- **Tests:** berichten lekken niet vooruit (ook de feiten, de namen achter de bijnamen en het antwoord niet), puntenverloop per bericht, aliassen, strafpunten, daglimiet, `MaxVrouwenPerDay` en de validatie van de seeder. Review door `spelregel-reviewer`.

## Notities

- 2026-11-05: uitgewerkt. Het type past in de familie van onthullende types, met een voorbeeldchat.
- 2026-11-05: afgestemd met de eigenaar: 6 berichten, meteen in de mix, 100 chats om te starten, Red Flames mogen, en de afzenders krijgen bijnamen (echte en verzonnen, vriendelijk, op basis van een gewoonte of een uiterlijk kenmerk). Status naar `klaar`.
- 2026-11-05: startvoorraad verhoogd naar 150. Alle 150 geschreven (verdeling: 75 Belgische clubs, 38 Belgische nationale ploegen en vrouwenclubs, 37 buitenland; 14 met vrouwen). Elke chat ging door `inhoud-controleur`; alle verbeterde berichten en de herschreven chats van de nationale ploegen gingen er een tweede keer door. Status `review` tot de eigenaar ze nagelezen heeft. Les uit de controle: bij nationale ploegen verraden tegenstanders in bericht 1–3 het land al, dus die staan pas vanaf bericht 4; clubbijnamen (zoals "Les Coalisés") horen bij de aliassen zodat de seeder ze tegenhoudt.
- Raakvlak met [046](046-vraagtype-bijnaam.md) "Bijnaam": de echte bijnamen die we voor de chats verzamelen, kunnen ook daar dienen.
- 2026-11-05: na het testen: berichten om de 6 s (was 8), en alle 150 chats herschreven tot echte gesprekken: 344 antwoorden met citaat, 200 berichten met een @vermelding, 347 met reacties, veel meer rollen en nieuwe kleedkamerbijnamen. De feiten bleven gelijk; drie controleurs lazen de nieuwe teksten na en vonden o.a. een fout totaal (Kortrijk), een omgedraaide uitslag (Cercle), een fout feit (Eto'o was geen topschutter), clichés (pasta bij Italië) en bijnamen over afkomst (Den Hollander, Den Duts, Pantera). Nieuwe controle in de seeder: ook de afzender mag de ploeg niet verraden ("Clubfotograaf" bij Club Brugge).
