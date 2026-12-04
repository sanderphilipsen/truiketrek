namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Eenmalige herbeoordeling van de daily van 4/12/2026: "Eto" en "Gillet" werden ten onrechte fout gerekend, en wat
/// iemand typte is niet meer te achterhalen. Iedereen die die vragen speelt of speelde, krijgt de volle punten
/// (<see cref="Herbeoordeling"/>). Draait bij de opstart, dan om de <see cref="Interval"/> zolang 4/12 loopt (voor wie
/// nog speelt) en nog één keer na middernacht. Daarna doet het niets meer.
/// </summary>
public class HerbeoordelingRunner(IServiceScopeFactory scopes, TimeProvider clock, ILogger<HerbeoordelingRunner> logger)
    : BackgroundService
{
    public static readonly DateOnly Dag = new(2026, 12, 4);
    public static readonly string[] Namen = ["Samuel Eto'o", "Jean-François Gillet"];
    public const string Reden = "\"Eto\" en \"Gillet\" werden ten onrechte fout gerekend: iedereen krijgt de volle punten van die vraag.";
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var lopend = QuizClock.Today(clock) <= Dag;
            await RunOnceAsync();
            if (!lopend) return; // de ronde na middernacht was de laatste
            try { await Task.Delay(Interval, clock, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }

    public async Task RunOnceAsync()
    {
        try
        {
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<Herbeoordeling>().NeutraliseerAsync(Dag, Namen, Reden);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Herbeoordeling van {Dag} mislukt", Dag);
        }
    }
}
