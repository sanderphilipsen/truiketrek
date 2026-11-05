# 051 – Vraagtype "De Curve": welke ploeg is dit?

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** M (bouw M, inhoud S–M)
- **Aangemaakt:** 2026-11-04
- **Bron:** out-of-the-box-brainstorm nieuwe vraagtypes (2026-11-04), aangepast door de eigenaar: de eindstand van een ploeg over 20 jaar, en dan de ploeg raden

## Waarom

Elke club heeft een eigen verloop: de opgang van Genk, de jaren van Standard bovenaan, een club die degradeert en terugkomt. Als grafiek wordt dat verhaal een vorm die je kan herkennen. Je moet geen feit kennen maar het verloop van een club "voelen". Dat is een nieuw soort kennis, en het ziet er mooi uit op een gsm.

## Wat

- Je ziet een lijngrafiek zonder naam: per seizoen de **eindplaats** van één ploeg, over de **laatste 20 seizoenen** (bv. 2006-07 t/m 2025-26).
- De y-as is omgekeerd: plaats 1 bovenaan. Een stippellijn toont de degradatiegrens; seizoenen in een lagere klasse staan onder die lijn (of worden grijs getoond, zie open vragen).
- Je typt de ploeg, of vraagt 4 keuzes voor de helft van de punten.
- Bij een fout antwoord krijg je hints: eerst worden de **kampioenstitels** gemarkeerd met een 🏆, daarna de **bekerwinsten**, daarna één seizoen met de naam van de topschutter.
- Na het antwoord verschijnt de clubnaam en kleurt de lijn in de clubkleuren.

### Voorbeeld van de vorm

```
plaats
  1 ┤        ●           ●
  3 ┤  ●   ●   ●   ●   ●   ●
  6 ┤●       ...
 10 ┤
 16 ┤- - - - - - - - - - - - - (degradatie)
    └──────────────────────────
     06-07 ...          25-26
```

*(Alleen om de vorm te tonen. De echte grafieken komen uit de echte eindstanden, met bronnen.)*

### Voorstel spelregels

- **100 punten** per vraag, mixbaar, ook online. Zelfde verloop als Het Gat: 30 seconden, 100 → 50 (sneller = meer), −5 per foute ploeg, de helft met de keuzes. Elke hint kost een vast aantal punten.
- **Afleiders** bij de keuzes: ploegen met een gelijkaardig verloop (zelfde gemiddelde plaats), zodat de grafiek zelf het verschil moet maken.
- Server-autoriteit zoals altijd: de client krijgt alleen de reeks plaatsen, geen clubnaam en geen clubkleuren.

## Open vragen

1. **Welke ploegen?** Alleen ploegen die minstens een groot deel van de 20 jaar in de hoogste klasse speelden, of ook ploegen die vaak op en neer gingen (dat zijn juist de herkenbaarste curves)?
2. **Seizoenen in een lagere klasse:** plaats in tweede klasse doortellen onder de streep (bv. 18 + plaats), of gewoon "2e klasse" tonen zonder plaats?
3. **Play-offs:** de plaats **na de play-offs** gebruiken, zoals bij [Eindstand](045-vraagtype-eindstand.md) beslist? Dan zijn beide types consistent.
4. **Altijd 20 jaar, of variabel?** Een kortere periode (10 jaar) is moeilijker; dat kan de moeilijkheid regelen.
5. **Ook buitenlandse competities** (Premier League, Eredivisie, ...) of alleen België? Buitenland is moeilijker maar geeft veel bekende verhalen.
6. **Ook spelers?** Goals per seizoen van een speler als tweede soort curve, of houden we het bij ploegen?

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Curve`, regels in `QuestionRules`, een DTO met de reeks (seizoen, plaats, klasse) zonder clubnaam.
- **Server:** de data is een **volledige eindstand per seizoen** (alle plaatsen, niet alleen de top 6). Eén tabel per seizoen geeft meteen de curve van elke club, dus dit kan dezelfde bron worden als die van [Eindstand](045-vraagtype-eindstand.md), uitgebreid met alle rijen. Clubaliassen uit Het Gat hergebruiken; fusies en naamswijzigingen als één club behandelen (zie beslissing 6 bij Eindstand).
- **Client:** lijngrafiek in SVG op gsm-formaat, een animatie die de lijn tekent, en de clubkleuren na het antwoord (`ux-designer`, `animatie-bouwer`).
- **Inhoud:** `speler-redacteur` vult de volledige Belgische eindstanden van 2006-07 t/m 2025-26 aan met bronnen, `inhoud-controleur` controleert ze.
- **Tests:** geen clubnaam in de DTO, afleiders nooit het antwoord, beoordeling met aliassen, daglimiet.

## Notities
