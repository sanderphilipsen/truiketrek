using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Client.Shared;

/// <summary>
/// Wat de daily en de online partijtjes allebei tonen tijdens een vraag: de punten die je nu kan verdienen
/// en wanneer er een nieuwe tip of stap aankomt. De server rekent de punten zelf na.
/// </summary>
public static class QuestionDisplay
{
    public static string PointsNow(QuestionType type, QuestionView? view, double elapsed, int wrongGuesses, double timeLimit) => type switch
    {
        QuestionType.WieBenIk => GameRules.PointsAt(elapsed, wrongGuesses).ToString(),
        // Close-up: 5 minder per stap (de stappen gaan sneller).
        QuestionType.CloseUp => QuestionRules.CloseUpPoints(Math.Max(1, view?.Step ?? 1), wrongGuesses).ToString(),
        // Carrièrepad, wissel, rugnummer, mannetje en kluts: 100 bij de eerste stap, 10 minder per extra stap, minimum 50.
        _ when QuestionRules.Reveals(type) => QuestionRules.RevealPoints(Math.Max(1, view?.Step ?? 1), wrongGuesses).ToString(),
        // Spelersfiche: hetzelfde, maar een foute naam kost niets (die opent al een veld).
        QuestionType.Fiche => QuestionRules.RevealPoints(Math.Max(1, view?.Step ?? 1), 0).ToString(),
        QuestionType.Counter => $"{view?.Found ?? 0}/{view?.Total ?? 0}",
        // Kaart: wat al juist staat (clubs in deel 1, stadions in deel 2); de server rekent de punten.
        QuestionType.Kaart => (view?.Pins?.Sum(p => p.Hits ?? 0) ?? 0).ToString(),
        QuestionType.Emoji => QuestionRules.EmojiPoints(elapsed, wrongGuesses).ToString(),
        QuestionType.Gat => QuestionRules.GatPoints(elapsed, wrongGuesses, view?.Gat?.Choices is not null).ToString(),
        QuestionType.Eindstand => QuestionRules.EindstandPoints(elapsed, wrongGuesses, view?.Eindstand?.Choices is not null).ToString(),
        QuestionType.Snelvuur or QuestionType.NietBij => QuestionRules.SpeedPoints(elapsed, timeLimit).ToString(),
        QuestionType.Jaar => "100",
        QuestionType.Volgorde => QuestionTypes.Get(QuestionType.Volgorde).MaxPoints.ToString(),
        QuestionType.Opstelling => $"{LineupFound(view)}/{view?.Lineup?.Count(s => s.IsBlank) ?? 0}",
        QuestionType.Krant or QuestionType.Lijst => $"{view?.Found ?? 0}/{view?.Total ?? 0}",
        QuestionType.Detective => (view?.Detective?.PointsNow ?? 0).ToString(),
        QuestionType.Makelaar => (view?.Makelaar?.PointsNow ?? 0).ToString(),
        QuestionType.Weegschaal => (view?.Weegschaal?.PointsNow ?? 0).ToString(),
        // Koppelen: wat alles juist nu waard is (de server rekent bij het insturen).
        QuestionType.Koppelen => QuestionRules.KoppelenPoints(QuestionRules.KoppelenPairs, elapsed).ToString(),
        _ => "",
    };

    /// <summary>
    /// Tekst voor een (verborgen) aria-live-regio bij de klok: schermlezers lezen de klok niet elke seconde voor,
    /// enkel als hij onder de 10 en onder de 3 seconden zakt.
    /// </summary>
    public static string ClockAnnouncement(double secondsLeft) => secondsLeft switch
    {
        <= 0 => "",
        <= 3 => "Laatste 3 seconden",
        <= 10 => "Nog minder dan 10 seconden",
        _ => "",
    };

    public static string PointsLabel(QuestionType type) => type switch
    {
        QuestionType.Jaar => "punten bij het exacte jaar",
        QuestionType.Opstelling or QuestionType.Lijst => "namen gevonden",
        QuestionType.Krant => "gaten ingevuld",
        QuestionType.Detective => "punten als je nu de dader aanwijst",
        QuestionType.Makelaar => $"punten, +{QuestionRules.MakelaarDealPoints} per deal en commissie op het einde",
        QuestionType.Volgorde => "punten bij de juiste volgorde",
        QuestionType.Koppelen => $"punten als alles juist is ({QuestionRules.KoppelenPointsPerPair} per koppeling, sneller = meer)",
        QuestionType.Weegschaal => $"punten, tot {QuestionRules.WeegschaalScaleMax(0)} per weegschaal (sneller = meer)",
        QuestionType.Kaart => "juist geplaatst",
        QuestionType.Counter => $"spelers geraden (+{QuestionRules.CounterPointsPerPlayer} per speler)",
        QuestionType.WieBenIk or QuestionType.Emoji => "punten",
        _ when QuestionRules.Reveals(type) => "punten",
        QuestionType.Fiche => "punten, elk veld −10",
        _ => "punten, sneller = meer",
    };

    /// <summary>Is er een nieuwe tip of stap vrijgegeven sinds de laatste toestand van de server?</summary>
    public static bool MoreHintsDue(QuestionType type, QuestionView? view, int visibleHints, double elapsed, double timeLimit) => type switch
    {
        QuestionType.WieBenIk => GameRules.VisibleHints(elapsed) > visibleHints,
        QuestionType.Fiche =>
            QuestionRules.FicheClockStep(elapsed) > (view?.Step ?? 1) && elapsed < timeLimit - QuestionRules.ExtraSeconds(type),
        _ when QuestionRules.Reveals(type) =>
            QuestionRules.RevealStep(elapsed, view?.Steps ?? 1, QuestionRules.StepSeconds(type)) > (view?.Step ?? 1)
            && elapsed < timeLimit - QuestionRules.ExtraSeconds(type),
        _ => false,
    };

    /// <summary>
    /// Het teken in een vragenlijst (daily, special, academie): ✓ juist, "deels" deels juist (een deelscore bij een type
    /// met deelpunten, zie <see cref="QuestionRules.PartialScores"/>), ✗ fout.
    /// </summary>
    public static (string Symbol, string Label) Mark(QuestionSummary q) => q switch
    {
        { Correct: true } => ("✓", "juist"),
        { Partial: true } => ("deels", "deels juist"),
        _ => ("✗", "fout"),
    };

    /// <summary>De CSS-klasse van een vraag in een vragenlijst.</summary>
    public static string ListCss(QuestionSummary q) => q switch
    {
        { Correct: true } => "ok",
        { Partial: true } => "partial",
        { Correct: false } => "fail",
        { Status: QuestionStatus.NotStarted } => "todo",
        _ => "busy",
    };

    /// <summary>Opstelling: hoeveel open plaatsen al ingevuld zijn.</summary>
    public static int LineupFound(QuestionView? view) => view?.Lineup?.Count(s => s.IsBlank && s.Name is not null) ?? 0;

    public static string Percent(double fraction) =>
        (Math.Clamp(fraction, 0, 1) * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
}
