# 057 – Feestteksten: het Sinterklaasgedicht en de Nieuwjaarsbrief

- **Soort:** feature (vraagtype + twee specials)
- **Status:** klaar (Sinterklaas), concept (Nieuwjaar)
- **Prioriteit:** midden (tijdgebonden: 5 december en 1 januari)
- **Moeite:** S (bouw), M (teksten: handwerk)
- **Aangemaakt:** 2026-11-04
- **Bron:** brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar; Nieuwjaarsbrief toegevoegd door de eigenaar

## Waarom

Twee typisch Vlaamse tradities, elk op een vaste datum: het **Sinterklaasgedicht** (5–6 december) en de **Nieuwjaarsbrief** die kinderen voorlezen aan meter en peter (1 januari). Allebei zijn het teksten met een herkenbare vorm en een knipoog, ideaal om tips in te verstoppen. Het geeft de app twee feestmomenten waar spelers naar uitkijken, en de teksten zijn grappig genoeg om te delen.

De mechaniek is die van *Wie ben ik?*: een tekst met tips, de speler raadt de voetballer. Alleen de vorm en de toon zijn nieuw.

## Wat

### Variant A: het Sinterklaasgedicht (rond 5 december)

- Sinterklaas schrijft een rijmend gedicht **aan** een speler, met plagerijtjes en tips:
  > *Sint hoorde dat je in het zuiden woont,*
  > *waar men je met een muurschildering beloont...*
- De strofes verschijnen één voor één (zoals een gedicht dat voorgelezen wordt). Hoe vroeger je raadt, hoe meer punten.
- Na het antwoord: het volledige gedicht, ondertekend door *"Sint en Piet"*, met per strofe de uitleg van de tip.

### Variant B: de Nieuwjaarsbrief (rond 1 januari)

- Een nieuwjaarsbrief in de stijl van een kinderbrief, met krullerige letters en een versierde rand, **van** een speler aan zijn "meter of peter": zijn eerste club, zijn jeugdtrainer of zijn bondscoach.
  > *Liefste peter,*
  > *Dank je dat je mij als kleine jongen in jouw jeugd liet spelen, ook al was ik altijd te laat op training...*
  > *Ik wens je een gelukkig nieuwjaar en veel goals!*
- De zinnen komen één voor één, en jij raadt **wie de brief schreef**. Bonus: raad ook aan wie hij gericht is (de club of trainer).

*(Voorbeelden alleen om de vorm te tonen. Echte teksten bevatten alleen tips die op feiten berusten, met bron.)*

### Huisregels voor de teksten

Dezelfde als bij [De Groepschat](050-vraagtype-groepschat.md):

- **Elke tip berust op een feit** met bron.
- **Zichtbaar verzonnen:** een vaste melding *"Verzonnen gedicht/brief. De tips kloppen."* De Nieuwjaarsbrief legt woorden in de mond van een echte speler; daarom altijd warm en positief, nooit spottend of privé.
- Plagerijtjes in het Sinterklaasgedicht mogen (dat hoort bij de traditie), maar alleen over voetbal: een gemiste penalty, een rare transfer, een kapsel uit de pers. Nooit over privéleven of gezondheid.

### Voorstel spelregels

- **100 punten** per tekst, puntenverloop per getoonde strofe of zin (zoals de tips bij *Wie ben ik?*).
- Antwoord intypen met `AnswerMatcher` (spelersnaam), bonus voor de geadresseerde in variant B.
- **Alleen in een special**, niet mixbaar in de gewone daily: zo blijft het iets van die dag.
- Server-autoriteit zoals altijd: strofes en zinnen worden één voor één vrijgegeven, de naam nooit vooraf.

## Beslissingen

### 2026-11-04 (Sinterklaas, variant A)

1. **Datum:** live in 2026. Het wordt **de daily van 6 december** (Sinterklaasdag), niet een aparte special.
2. **Vorm:** die daily bestaat **alleen uit gedichten**, zoals [Detectivedag](022-detectivedag.md) een daily met alleen zaken is. Er zijn geen andere vraagtypes die dag.
3. **Onderwerp:** gedichten over **spelers én clubs**. De beoordeling moet dus ook clubnamen aanvaarden (clubaliassen uit Het Gat hergebruiken).
4. **Delen:** **geen** deelknop.
5. **Aantal:** **5 gedichten van elk 200 punten** (samen 1000). Eerst gekozen: 1 gedicht van 1000; dezelfde dag gewijzigd naar 5 × 200.
6. **Punten per gedicht (bevestigd 04/11):** 5 strofes. Raden na de eerste strofe = 200, elke extra strofe −30 (200, 170, 140, 110, 80). Elk fout antwoord kost 20, maximaal 3 pogingen.
7. **Mix (bevestigd 04/11):** 3 gedichten over spelers en 2 over clubs, van makkelijk naar moeilijk. `moeilijkheid-inschatter` kijkt ze vooraf na.

## Open vragen

*(Vragen 1, 2, 4 en 6 zijn voor Sinterklaas beantwoord in de beslissingen hierboven; ze blijven open voor de Nieuwjaarsbrief.)*

1. **Hoe lang loopt elke special?** Sinterklaas van 1 t/m 6 december (een gedicht per dag)? Nieuwjaar van 1 t/m 6 januari (de traditie loopt tot Driekoningen)?
2. **Een volledige special met alleen deze teksten**, of één feesttekst als slotvraag in een gewone daily met een feestelijk thema?
3. **Hoeveel teksten?** Voorstel: 6 gedichten en 6 brieven per jaar. Elk jaar nieuwe, of mogen ze terugkomen?
4. **Ook een gedicht over een club**, of alleen over spelers?
5. **Wie schrijft ze?** Rijmen is vakwerk. Een agent kan een eerste versie maken (`speler-redacteur` met bronnen), maar een mens moet ze nalezen op ritme en toon.
6. **Delen:** een knop om het gedicht of de brief als mooie afbeelding te delen na het spelen (zonder het antwoord voor wie het nog niet speelde)?
7. **Timing 2026:** voor 5 december moeten de teksten en de bouw klaar zijn in ±4 weken. Halen we dat, of starten we met Nieuwjaar?

## Aanpak (optioneel)

- **Shared:** één type `QuestionType.Feesttekst` met een subsoort (`Sinterklaas`, `Nieuwjaar`), regels in `QuestionRules`.
- **Server:** vragenbank `feesttekst.json` (soort, regels/strofes, antwoord, aliassen, geadresseerde, uitleg en bron per tip). Strofes één voor één vrijgeven zoals de tips bij *Wie ben ik?*.
- **Specials:** twee vaste sjablonen in `SpecialTemplates` (skill `special-voorbereiden`), met een eigen icoon (🎁 en 🥂).
- **Client:** twee vormgevingen: een perkamentrol met Sinterklaasletter, en een kinderbrief met versierde rand en krullerige letters (`ux-designer`); strofes die verschijnen alsof ze voorgelezen worden (`animatie-bouwer`).
- **Inhoud:** `speler-redacteur` schrijft de teksten met bronnen, `inhoud-controleur` controleert de feiten en de huisregels.
- **Tests:** strofes lekken niet vooruit, beoordeling, bonus voor de geadresseerde, daglimiet.

## Notities

- 2026-11-04: **beslist: we mikken op Sinterklaas 2026 (daily van 6 december)** voor het Sinterklaasgedicht (variant A). De Nieuwjaarsbrief volgt daarna, op dezelfde bouw.
- 2026-11-04: de eigenaar stelde de Nieuwjaarsbrief voor als tweede feesttekst; samengevoegd in één item omdat de mechaniek dezelfde is.
