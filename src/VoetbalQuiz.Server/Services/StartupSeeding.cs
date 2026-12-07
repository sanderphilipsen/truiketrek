using System.Diagnostics;
using System.Text.Json;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Laadt na het opstarten de spelers en de vragenbank uit de JSON-bestanden en verstuurt de releasenota van het
/// deployscript. Dit gebeurt pas zodra de app luistert: met duizenden vragen duurt het op Azure minuten, en Azure
/// stopt een container die niet binnen de opstartlimiet antwoordt (zo lag de app op 4/12/2026 25 minuten plat).
/// Tot het klaar is, speelt iedereen met de vragenbank van de vorige versie; de vragen van vandaag liggen toch al vast.
/// </summary>
public sealed class StartupSeeding(IServiceScopeFactory scopes, IHostApplicationLifetime lifetime, IWebHostEnvironment env,
    ILogger<StartupSeeding> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wachten tot de app luistert: hosted services starten vóór de webserver.
        var started = new TaskCompletionSource();
        using (lifetime.ApplicationStarted.Register(() => started.TrySetResult()))
        using (stoppingToken.Register(() => started.TrySetCanceled()))
        {
            try { await started.Task; }
            catch (TaskCanceledException) { return; }
        }

        var clock = Stopwatch.StartNew();
        try
        {
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<PlayerSeeder>().SeedAsync();
            await scope.ServiceProvider.GetRequiredService<QuestionSeeder>().SeedAsync();
            logger.LogInformation("Spelers en vragenbank geladen in {Seconds:0.0} s", clock.Elapsed.TotalSeconds);
            await SendReleaseNoteAsync(scope.ServiceProvider.GetRequiredService<NotificationService>());
        }
        catch (Exception ex)
        {
            // De app draait verder met de vragenbank van de vorige versie.
            logger.LogError(ex, "Spelers en vragenbank laden mislukt");
        }
    }

    /// <summary>Releasenota die het deployscript meegaf: als "Wat is er nieuw" naar alle spelers (één keer per versie).</summary>
    private async Task SendReleaseNoteAsync(NotificationService notifications)
    {
        var file = Path.Combine(env.ContentRootPath, "release-note.json");
        if (!File.Exists(file)) return;
        try
        {
            var note = JsonSerializer.Deserialize<ReleaseNote>(await File.ReadAllTextAsync(file), JsonSerializerOptions.Web);
            if (note is not { Version.Length: > 0 }) throw new JsonException("Geen versie in de releasenota.");
            if (await notifications.AddReleaseNoteAsync(new AnnouncementRequest(note.Title, note.Text, note.Link), note.Version))
                logger.LogInformation("Releasenota {Version} verstuurd: {Title}", note.Version, note.Title);
        }
        catch (Exception ex) when (ex is JsonException or QuizException)
        {
            logger.LogWarning(ex, "Releasenota in {File} niet verstuurd", file);
        }
    }
}
