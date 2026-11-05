# 053 – Vraagtype "Cryptisch": de voetbalcryptogram

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** S (bouw), M (inhoud: elke omschrijving is handwerk)
- **Aangemaakt:** 2026-11-04
- **Bron:** out-of-the-box-brainstorm nieuwe vraagtypes (2026-11-04), gekozen door de eigenaar

## Waarom

Een cryptische omschrijving vraagt geen feit maar een **aha-moment**: je moet de woordspeling doorzien. Dat trekt de puzzelaars aan, een ander publiek dan de feitenkenners, en het geeft het soort vraag waar mensen 's avonds nog over nadenken en die ze aan elkaar voorleggen. Het past bij het Vlaamse plezier in woordspelingen.

## Wat

- Je ziet een cryptische omschrijving met het aantal letters, zoals in een cryptogram: *"Omschrijving (8)"*.
- Het antwoord is een speler, club, stadion of voetbalterm.
- Onder de omschrijving staan lege vakjes voor de letters. Je typt het antwoord.
- **Hulp:** je kan een letter laten zien (kost punten), en na 30 seconden komt de categorie erbij (speler / club / stadion / term).
- Na het antwoord legt een korte zin de woordspeling uit.

### Voorbeelden van de vorm

> *[definitie] + [woordspel] (aantal letters)*
>
> Eén deel van de zin is een gewone omschrijving van het antwoord (bv. "Limburgse ploeg"), het andere deel leidt via een woordspeling naar hetzelfde antwoord (anagram, verborgen woord, klank, dubbele betekenis).
>
> *(Bewust geen uitgewerkt voorbeeld: een goede cryptische omschrijving is vakwerk. Echte omschrijvingen worden zorgvuldig geschreven en door een tweede persoon getest.)*

### Voorstel spelregels

- **100 punten** per vraag. Ruime tijd (60 seconden), want nadenken hoort erbij. Puntenverloop 100 → 50, −15 per getoonde letter, −10 voor de categorie.
- **Niet mixbaar in snelvuur.** Wel in de daily en als vaste "**raadsel van de dag**".
- Spelling: het antwoord moet juist gespeld zijn (de vakjes helpen), maar hoofdletters, accenten en koppeltekens tellen niet.
- Server-autoriteit zoals altijd: de client krijgt de omschrijving en het aantal letters, nooit het antwoord. Een getoonde letter komt van de server.

## Open vragen

1. **Hoe cryptisch?** Echte cryptogramregels (definitie + woordspel) of lossere "voetbalgrapjes"? Voorstel: twee niveaus, ★ (een knipoog) en ★★★ (echte cryptogram).
2. **Alleen Nederlands**, of ook Franse en Engelse woordspelingen (Standard, Union, ...)?
3. **Raadsel van de dag:** één vaste cryptische vraag per dag, los van de daily, met een eigen reeks ("12 dagen op rij opgelost")?
4. **Wie schrijft ze?** Dit is vakwerk. Een agent kan een eerste versie maken, maar elke omschrijving moet door een mens getest worden. Hoeveel om mee te starten? Voorstel: 30.
5. **Uitleg na het antwoord:** altijd tonen, of alleen op vraag (sommige spelers willen het zelf snappen)?

## Aanpak (optioneel)

Volg de skill `nieuw-vraagtype`:

- **Shared:** `QuestionType.Cryptisch`, regels in `QuestionRules` (tijd, kost per letter en per categorie), een DTO met omschrijving, aantal letters (per woord, bv. `(5,6)`) en moeilijkheid.
- **Server:** vragenbank `cryptisch.json` (omschrijving, antwoord, aliassen, categorie, uitleg). Beoordeling met `AnswerMatcher`, maar strenger op spelling dan bij andere types. Letters tonen via een aparte aanroep.
- **Client:** lege vakjes per letter (zoals een kruiswoordraadsel), typen vult de vakjes, een getoonde letter verschijnt in een andere kleur. Het toetsenbord uit `toetsenbord.css` hergebruiken.
- **Inhoud:** omschrijvingen schrijven en testen (zie open vraag 4), `moeilijkheid-inschatter` om de sterren te zetten.
- **Tests:** letters tonen lekt niet meer dan één letter per aanroep, beoordeling negeert hoofdletters en accenten, daglimiet.

## Notities
