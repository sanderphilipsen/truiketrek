# 056 – De Kantinebaas: speel tegen een personage

- **Soort:** feature
- **Status:** concept
- **Prioriteit:** midden
- **Moeite:** M–L (bouw M, teksten M)
- **Aangemaakt:** 2026-11-04
- **Bron:** out-of-the-box-brainstorm (2026-11-04), gekozen door de eigenaar

## Waarom

Nu speel je tegen de klok of tegen een anonieme tegenstander. De Kantinebaas is een **personage**: de man achter de toog van de voetbalkantine, die alles beter weet maar zich af en toe zeker vergist. Hij praat mee bij elke vraag. Dat geeft de app een stem en humor, en een nieuwe vaardigheid: leren **wanneer je hem kan vertrouwen**.

## Wat

- Bij een vraag zegt de Kantinebaas in een tekstballon wat hij denkt, in zijn eigen stijl:
  > *"Ah, dat is makkelijk, da's Wilmots... of was het nu Scifo? Nee, Wilmots. Zeker weten."*
- Hij heeft soms gelijk en soms niet. Zijn zekerheid ("zeker weten", "ik denk", "geen idee jong") zegt iets, maar niet alles: soms is hij heel zeker en toch fout.
- Na het antwoord reageert hij: trots als hij gelijk had, met een uitvlucht als hij fout zat (*"Ja maar dat was een strikvraag hé"*).

### Mogelijke spelvormen (zie open vragen)

1. **Duel tegen de Kantinebaas:** een reeks van 10 vragen; jij en hij antwoorden allebei, hij scoort ook. Wie wint de avond?
2. **Joker in de daily:** één keer per dag mag je "de Kantinebaas vragen". Dan gok je of je hem volgt.
3. **Alleen sfeer:** hij praat mee in de bestaande types, zonder invloed op de punten.

### Voorstel spelregels

- **De server beslist** vooraf of de Kantinebaas gelijk heeft en welke zin hij zegt. De client krijgt alleen zijn zin, nooit het juiste antwoord.
- **Betrouwbaarheid volgt een patroon** dat je kan leren: bv. sterk in Belgisch voetbal van de jaren 80–90, zwak in buitenlands voetbal van nu, en altijd zeker over Anderlecht (ook als hij fout zit). Zo wordt hem doorzien een vaardigheid.
- Als je hem volgt en hij zit fout, krijg je geen extra straf: het risico is dat je zelf fout zit.
- Gemiddeld heeft hij ±60% gelijk, zodat blind volgen niet loont.

## Open vragen

1. **Welke spelvorm(en)?** Duel, joker, sfeer, of een combinatie? Voorstel: start met het **duel** als aparte modus, de joker later.
2. **Vaste teksten of gegenereerd?** Vaste zinnen (een bibliotheek van sjablonen met de naam ingevuld) zijn goedkoop, snel en controleerbaar. Teksten laten maken door een taalmodel (Claude) zijn gevarieerder, maar kosten geld per vraag, zijn trager en moeten bewaakt worden. Voorstel: vaste sjablonen, eventueel vooraf gegenereerd en nagelezen.
3. **Hoe Vlaams?** Lichte tussentaal (*"da's"*, *"jong"*, *"hé"*) of echt dialect? Voorstel: lichte tussentaal, zodat iedereen het verstaat.
4. **Uiterlijk:** een getekend personage (avatar met schort en handdoek over de schouder), of alleen tekstballonnen?
5. **Eén personage of meerdere?** Later andere figuren: de Scout (zeker over jonge spelers), de Oud-international (alleen "vroeger"), de Supporter van de rivaal.
6. **Badges:** "Versla de Kantinebaas 10 keer", "Volg hem nooit en win toch"?
7. **Online:** kan hij in een online wedstrijd meepraten bij beide spelers (met verschillende zinnen)?

## Aanpak (optioneel)

- **Shared:** regels voor de Kantinebaas (betrouwbaarheid per categorie, zekerheidsniveaus, punten in het duel).
- **Server:** een service die per vraag beslist of hij gelijk heeft (deterministisch per dag), een fout antwoord kiest uit de afleiders die er al zijn, en een zin kiest uit de sjablonen per zekerheid en uitkomst. Bewaren bij het samenstellen van de reeks, zoals de keuzes bij Het Gat.
- **Client:** tekstballon met typanimatie, het personage met een paar gezichtsuitdrukkingen, zijn reactie na het antwoord (`ux-designer`, `animatie-bouwer`).
- **Teksten:** een sjablonenbibliotheek (±150 zinnen om mee te starten), geschreven en nagelezen op toon.
- **Balans:** `spel-econoom` rekent de betrouwbaarheid en de punten in het duel door.
- **Tests:** de zin van de Kantinebaas lekt het antwoord niet (zijn voorstel is enkel een voorstel), betrouwbaarheid per categorie, daglimiet.
- **Controle:** `spelregel-reviewer`.

## Notities
