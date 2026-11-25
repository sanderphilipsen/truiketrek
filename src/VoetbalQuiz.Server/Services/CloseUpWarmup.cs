namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Close-up: maakt na het opstarten stap 1 van elke foto alvast klaar. Zonder dit moest de eerste speler na een herstart
/// wachten tot SkiaSharp geladen was en de foto vervaagd was. Duurde dat langer dan een stap, dan kreeg hij al het adres van
/// stap 2 en zag hij stap 1 nooit, terwijl de klok liep.
/// </summary>
public sealed class CloseUpWarmup(CloseUpPhotos photos, ILogger<CloseUpWarmup> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield(); // het opstarten van de app niet ophouden
        var count = 0;
        var started = DateTime.UtcNow;
        foreach (var photo in photos.All())
        {
            if (stoppingToken.IsCancellationRequested) return;
            try
            {
                if (photos.Render(photo, 1) is not null) count++;
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, "Close-up: stap 1 van foto {Photo} kon niet klaargemaakt worden", photo);
            }
        }
        log.LogInformation("Close-up: stap 1 van {Count} foto's klaargemaakt in {Seconds:0.0} s", count, (DateTime.UtcNow - started).TotalSeconds);
    }
}
