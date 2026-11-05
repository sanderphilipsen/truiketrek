# 055 – Doolhof: kies je eigen route door de daily

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** L (nieuwe spelvorm, geen nieuwe inhoud nodig)
- **Aangemaakt:** 2026-11-04
- **Bron:** out-of-the-box-brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

In de daily krijgt iedereen dezelfde vragen in dezelfde volgorde. In het Doolhof kies je **zelf je route**: veilig en lang, of riskant en kort. Daardoor speelt iedereen een ander spel, en achteraf is er iets om over te praten ("ik ging rechts bij het derde kruispunt, jij?"). Het is geen nieuw vraagtype maar een nieuwe **spelvorm** die alle bestaande vragen gebruikt.

## Wat

- Je ziet een klein doolhof van bovenaf, met een ingang en een uitgang.
- Op elk kruispunt kies je een pad. Elk pad toont het **vraagtype** en de **moeilijkheid** (★ tot ★★★), en sommige paden zijn korter naar de uitgang.
- Een goed antwoord brengt je verder op dat pad. Een fout antwoord stuurt je **terug naar het vorige kruispunt** (je verliest tijd, niet je punten).
- Je speelt tot je de uitgang bereikt of de tijd op is.
- Achteraf zie je je eigen route, en de routes van je vrienden over hetzelfde doolhof.

### Voorbeeld van de vorm

```
 IN ─┬─ ★ Snelvuur ─── ★ Rugnummer ─── ★ Emoji ──┬─ UIT
     │                                           │
     └─ ★★★ Het Gat ───────── ★★ Eindstand ───────┘
```

*(Alleen om de vorm te tonen.)*

### Voorstel spelregels

- Eén doolhof per dag, voor iedereen hetzelfde (zelfde kaart, zelfde vragen per pad).
- **Punten:** elke vraag geeft punten zoals in zijn eigen type, met een bonus als je de uitgang bereikt, en een extra bonus voor een snelle route.
- **Valt binnen de daglimiet** van 1000 punten (of is dit een aparte modus naast de daily? zie open vragen).
- Server-autoriteit zoals altijd: de server weet waar je staat, beslist wat een fout antwoord kost, en geeft de vragen van een pad pas vrij als je dat pad kiest.

## Open vragen

1. **Vervangt het de daily op sommige dagen** (bv. een "Doolhofdag" per week, zoals Detectivedag en Lijstdag), of is het een aparte modus naast de daily?
2. **Wat kost een fout antwoord?** Terug naar het vorige kruispunt, of op dezelfde plaats een nieuwe vraag van hetzelfde type? Of een "muur" die het pad afsluit?
3. **Tijd:** een totale tijd voor het hele doolhof (bv. 5 minuten), of geen tijd en alleen een maximum aantal vragen?
4. **Grootte:** hoeveel kruispunten en vragen? Voorstel: 3–4 kruispunten, 6–10 vragen per route.
5. **Handgemaakt of gegenereerd?** Een generator kan elke dag een doolhof maken uit de bestaande vragen en hun moeilijkheid.
6. **Routes van vrienden:** tonen we ze pas na het spelen (om niet af te kijken)? Ook een "populairste route" van alle spelers?
7. **Spelregels en klassementen:** hoe vergelijk je spelers die een andere route namen eerlijk? `spel-econoom` laten doorrekenen.

## Aanpak (optioneel)

- **Shared:** het doolhof als model (knopen, paden, vraagtype en moeilijkheid per pad), regels voor punten en bonussen in `QuestionRules` of een eigen `MazeRules`.
- **Server:** een generator of beheer in het admin-paneel, een service die bijhoudt waar een speler staat (in de database, voor hervatten), vragen per pad samenstellen zoals bij de daily. Migratie voor de voortgang (skill `ef-migratie`).
- **Client:** het doolhof van bovenaf (SVG), je pion die meeloopt, de vraagschermen van de bestaande types hergebruiken, route-overzicht na afloop (`ux-designer`, `animatie-bouwer`).
- **Balans:** `spel-econoom` rekent de punten en bonussen door, zodat de riskante route niet altijd wint (of nooit).
- **Tests:** speler kan geen pad overslaan, vragen van een niet-gekozen pad lekken niet, daglimiet, hervatten na herladen.
- **Controle:** `spelregel-reviewer`, `mobiel-tester`.

## Notities
