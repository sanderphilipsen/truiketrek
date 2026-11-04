# 059 – Dagklassement: terugbladeren naar vorige dagen (en specials)

- **Soort:** ux
- **Status:** gedaan
- **Prioriteit:** midden
- **Moeite:** M
- **Aangemaakt:** 2026-11-04
- **Bron:** verbeterpunten van de eigenaar (2026-11-04)

## Waarom

Het tabblad *Vandaag* toont enkel de daily van vandaag. Wie wil nakijken wie gisteren won, of hoe de stand van een special was, kan nergens terecht. Bij *Maand* kan je al bladeren met ‹ ›; hetzelfde patroon bij de dag is logisch en vertrouwd.

## Wat

- Het tabblad heet **Dag** (in plaats van *Vandaag*) en krijgt dezelfde navigatie als *Maand*: `‹ dinsdag 3 november ›`. Volgende is uitgeschakeld op vandaag.
- Terug tot de eerste dag met een daily (oktober 2026); daarvoor is ‹ uitgeschakeld.
- **Specials in dezelfde navigatie:** valt er op die dag een special, dan verschijnen onder de datum keuzechips: `Daily · 🎃 Halloween Special`. Zonder special geen chips.
- Datum (en eventueel special) staan in het adres, zoals tab en maand nu, zodat "terug" na een spelersprofiel op dezelfde plek uitkomt.
- De knop "Speel de daily" (wie nog niet speelde) verschijnt enkel op vandaag.
- Op een afgelopen dag: de dagwinnaar krijgt zijn kroontje/markering, zoals in het huidige dagklassement.

## Open vragen

1. **Specials als chip bij de dag, of als eigen stap in de navigatie?** Voorstel: chips onder de datum. Een special die meerdere dagen loopt, toont dan op elke dag de stand van dát speeldag (of het totaal van de special?).
2. **Hoe ver terug?** Onbeperkt (sinds start), of enkel de lopende en vorige maand?
3. **Specials uit het verleden die niet op een gewone dag vielen** (bv. avondspecial): moeten die ook vindbaar zijn, of volstaat de link op de specialpagina?
4. **Kalenderkeuze:** enkel ‹ ›, of ook tikken op de datum om een kalender te openen (zoals in de Academie, 037)? Voorstel: eerst enkel ‹ ›.

## Aanpak (optioneel)

- **Server:** `GET /api/leaderboard/day/{date}` (en `?special={id}`) naast de bestaande dag- en maandroutes; weigeren voor datums in de toekomst. Een kleine lijst "welke specials vielen op deze dag".
- **Client:** `Klassement.razor` hergebruikt `month-nav` en `LeaderboardList`.
- **Spelregels:** geen lek: vandaag blijft zoals nu, toekomstige dagen geven 400/404. Test daarvoor (`spelregel-reviewer`, `test-bouwer`).

## Notities

- 2026-11-04: gebouwd. Tabblad heet **Dag**, ‹ › tot de eerste daily, specials van die dag als keuzeknop (het klassement van de hele special). Adres: `?dag=2026-10-31&special=22`. Afgelopen dagen tonen wie naspeelde (zoals in de academie). Endpoint `GET /api/leaderboard/day/{date}` weigert dagen in de toekomst. Open vragen 2–4 beantwoord met de voorstellen (onbeperkt terug, geen kalender).
