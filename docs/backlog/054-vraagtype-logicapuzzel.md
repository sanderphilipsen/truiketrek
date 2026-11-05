# 054 – Vraagtype "Logicapuzzel": wie speelt waar met welk nummer?

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** M–L (bouw M–L: raster en generator, inhoud S dankzij bestaande data)
- **Aangemaakt:** 2026-11-04
- **Bron:** out-of-the-box-brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

Een logicapuzzel (Einstein-raadsel) los je op met redeneren. Hier gebruiken we **echte voetballers**, zodat je met voetbalkennis sneller bent: wie weet dat De Ketelaere bij Atalanta speelt, kan meteen een vakje invullen. Wie het niet weet, kan het toch nog oplossen door te redeneren. Zo is de puzzel haalbaar voor iedereen, maar sneller voor de kenner. Dat is een combinatie die geen enkele voetbalquiz heeft.

## Wat

- Je krijgt 4 spelers, 4 clubs en 4 rugnummers (of: positie, land, geboortejaar, ...).
- Een paar aanwijzingen, bijvoorbeeld:
  - *"De speler van Genk draagt geen 9."*
  - *"Nummer 7 speelt niet in Italië."*
  - *"De jongste van de vier draagt het hoogste nummer."*
- Je vult een raster in: per speler een club en een nummer. Je kan ook kruisjes zetten (dit kan niet) zoals in een echt logicaraster.
- Je bevestigt als alles ingevuld is.

### Voorbeeld van de vorm

| | Club | Nummer |
|---|---|---|
| Speler A | ? | ? |
| Speler B | ? | ? |
| Speler C | ? | ? |
| Speler D | ? | ? |

*(Alleen om de vorm te tonen. Echte puzzels gebruiken gecontroleerde data met een peildatum.)*

### Voorstel spelregels

- **100 punten** per puzzel: per juist ingevulde cel een deel, met een tijdsfactor. Ruime tijd (2–3 minuten).
- **Niet in snelvuur of online**; wel in de daily als laatste vraag (de "eindbaas"), of als vast "raadsel van de dag".
- **Altijd precies één oplossing**, ook voor iemand die de voetbalfeiten **niet** kent. De voetbalkennis is een snelweg, geen voorwaarde. De generator controleert dat met een oplosser.
- Server-autoriteit zoals altijd: de client krijgt spelers, categorieën en aanwijzingen, nooit de oplossing.

## Open vragen

1. **Grootte:** 3×3 (snel, ±1 minuut) of 4×4 (echte puzzel)? Of allebei als moeilijkheid.
2. **Welke categorieën?** Club, rugnummer, positie, land, geboortejaar, ... Voorstel: start met club + rugnummer, want die data is er al (`rugnummer.json`).
3. **Moet de puzzel oplosbaar zijn zonder voetbalkennis?** Voorstel: ja (zie spelregels). Alternatief: sommige puzzels vragen bewust kennis, die zijn dan moeilijker.
4. **Gedeeltelijke punten** per cel, of alles-of-niets?
5. **Handgemaakt of gegenereerd?** Een generator maakt elke dag een nieuwe puzzel uit de data; handgemaakt geeft mooiere aanwijzingen. Voorstel: genereren, met een redacteur die de aanwijzingen leesbaar maakt.
6. **Tijdgevoelig:** clubs en rugnummers veranderen. Alleen data met `asOf` gebruiken, of puzzels in het verleden zetten ("in het seizoen 2018-19")?

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Logicapuzzel`, regels in `QuestionRules`, een DTO met spelers, categorieën en aanwijzingen, antwoord-DTO met het ingevulde raster.
- **Server:** een **generator** die 4 spelers en hun eigenschappen kiest uit de data, aanwijzingen maakt en met een kleine oplosser (backtracking) controleert dat er precies één oplossing is, ook zonder voetbalfeiten. Gegenereerde puzzels per dag bewaren, zoals de keuzes bij Het Gat.
- **Client:** een raster dat op 375 px past, tikken om een waarde te kiezen, lang drukken voor een kruisje, aanwijzingen die je kan afvinken (`ux-designer`).
- **Inhoud:** bestaande data van spelers en rugnummers; `inhoud-controleur` voor wat er nog ontbreekt.
- **Tests:** generator geeft altijd precies één oplossing, de oplossing lekt niet naar de client, beoordeling per cel, daglimiet.
- **Controle:** `spelregel-reviewer`, `mobiel-tester` (raster op gsm-formaat).

## Notities
