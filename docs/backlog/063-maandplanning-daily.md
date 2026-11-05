# 063 – Maandplanning van de daily met automatische aanvulling (admin)

- **Soort:** feature
- **Status:** idee
- **Prioriteit:** midden
- **Moeite:** M
- **Aangemaakt:** 2026-11-04
- **Bron:** eigen idee van de eigenaar

## Waarom

De huidige **weekplanning** (`/admin/planning`) legt per weekdag één vraagtype of mix vast, en dat herhaalt zich elke week. Daardoor komen dezelfde types altijd op dezelfde dag terug, en nieuwe of zelden gespeelde types krijgen weinig kansen. Wie een bepaalde datum wil vullen (een special, een thema, een feestdag) kan dat niet per dag.

Tegelijk kijkt de admin hier soms weken niet naar. De planning moet dan **vanzelf goed verder lopen**, zonder dat er een lege of eentonige dag ontstaat.

## Wat

- De weekplanning wordt een **maandplanning**: een kalender per maand waarin de admin **per datum** het vraagtype (of een mix, kaartdag met land, Detectivedag, ...) kiest.
- **De keuze van de admin is altijd baas.** Een dag die de admin zelf invult, wordt nooit door de automaat aangepast.
- Dagen die de admin **leeg laat**, vult een **automatische keuze** in. Die kijkt onder meer naar:
  - welk type **het langst geleden** gespeeld is;
  - geen hetzelfde type twee dagen na elkaar (of binnen een paar dagen);
  - uitgeschakelde types en types met **te weinig voorraad** worden overgeslagen;
  - de vaste rubrieken blijven (zondag = De Zondag).
- In de kalender zie je duidelijk het verschil tussen **door jou gekozen** en **automatisch ingevuld** (bv. een ander kleurtje of een "auto"-label). Een automatische dag kan je met één tik overnemen of vervangen.
- Ook als de admin maanden niet kijkt, loopt de planning door: de automaat vult altijd minstens de komende dagen in.

## Open vragen

1. **Wanneer kiest de automaat?** Vooraf (bv. elke nacht de komende 14 dagen vastleggen, zodat de admin die ziet en kan bijsturen) of pas op de dag zelf? Voorstel: vooraf vastleggen, zodat wat in de kalender staat ook echt gespeeld wordt.
2. **Mag een automatische dag nog wijzigen** als de admin later andere dagen invult (bv. om twee keer hetzelfde type na elkaar te vermijden)? Voorstel: ja, zolang de dag nog niet gestart is.
3. **Wat met de bestaande weekplanning?** Volledig vervangen, of blijft ze als **standaardpatroon** waar de automaat van vertrekt (bv. "woensdag liefst een mix")?
4. **Kiest de automaat ook mixen**, kaartdagen (met een land) en Detectivedagen, of enkel enkelvoudige types?
5. **Gewichten:** moeten sommige types vaker komen dan andere (populaire types, nieuwe types die bekend moeten raken), los van "langst geleden"?
6. **Specials:** houdt de automaat rekening met geplande specials op die dag?
7. **Meldingen:** wil je een signaal (bv. in het admin-paneel) als een type door gebrek aan voorraad overgeslagen werd?

## Aanpak (optioneel)

- **Data/migratie:** nieuwe tabel per datum (bv. `DailyPlanDay`: datum, type, mix, kaartland, `IsAuto`) naast of in plaats van `DailyScheduleDay` (per `DayOfWeek`). Skill `ef-migratie`.
- **Shared:** regels voor de automaat (minimum afstand tussen hetzelfde type, hoeveel dagen vooruit) in `QuestionTypes`/een rules-klasse, niet hardcoded in de server.
- **Server:** `QuestionPicker` leest eerst de datum, anders de automaat. Een achtergrondtaak of luie invulling ("bij het opvragen van een dag zonder plan") die de komende dagen vult. Voorraadcheck hergebruiken uit de admin-voorraad.
- **Client:** `AdminPlanning.razor` wordt een maandkalender (vergelijkbaar met de Academie-kalender, zie [037](037-academie-kalender.md)), met per dag de keuze en een "auto"-markering. `ux-designer`, `mobiel-tester` op 375 px.
- **Tests:** admin-keuze wint altijd, geen leeg gat als niemand plant, geen herhaling binnen de minimumafstand, uitgeschakelde of lege types worden overgeslagen, een gestarte dag wijzigt niet meer.

## Notities

- Eerst concept en open vragen afstemmen met de eigenaar vóór de bouw.
