using System.Threading.RateLimiting;
using VoetbalQuiz.Server.Endpoints;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Remmen tegen scripts: aanmelden en registreren per IP (tegen wachtwoorden raden en accounts blokkeren via de lockout),
/// feedback en partijtjes aanmaken per speler (tegen spam). Ruim genoeg dat een gewone speler er nooit tegenaan loopt.
/// </summary>
public static class RateLimits
{
    public const string SignIn = "aanmelden";
    public const string PerUser = "per-speler";

    public static IServiceCollection AddQuizRateLimits(this IServiceCollection services) => services.AddRateLimiter(o =>
    {
        o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        // Zelfde vorm als de andere fouten, zodat de app een leesbare melding toont.
        o.OnRejected = (ctx, token) => new ValueTask(ctx.HttpContext.Response.WriteAsJsonAsync(
            new ErrorResponse("Te veel pogingen. Probeer het over enkele minuten opnieuw."), token));
        // Achter Azure zet UseForwardedHeaders het echte IP (meest rechtse X-Forwarded-For) in RemoteIpAddress.
        o.AddPolicy(SignIn, ctx => RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "?",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));
        o.AddPolicy(PerUser, ctx => RateLimitPartition.GetFixedWindowLimiter(
            ctx.User.Identity?.IsAuthenticated == true ? ctx.User.UserId() : ctx.Connection.RemoteIpAddress?.ToString() ?? "?",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
    });
}
