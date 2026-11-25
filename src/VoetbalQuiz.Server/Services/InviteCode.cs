using System.Security.Cryptography;
using System.Text;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Registreren enkel met de uitnodigingscode uit de configuratie (Registration:InviteCode), zodat niet iedereen
/// er accounts bij kan maken, bv. een tweede account om online rating en zeges te oogsten. Zonder code ingesteld
/// is registreren open, zoals lokaal. Spelers die al een account hebben merken er niets van.
/// </summary>
public static class InviteCode
{
    public const string ConfigKey = "Registration:InviteCode";

    public static bool IsRequired(IConfiguration config) => !string.IsNullOrWhiteSpace(config[ConfigKey]);

    /// <summary>Hoofdletters en spaties rond de code tellen niet mee; vergelijken in constante tijd.</summary>
    public static bool Accepts(IConfiguration config, string? code)
    {
        if (!IsRequired(config)) return true;
        var expected = Encoding.UTF8.GetBytes(config[ConfigKey]!.Trim().ToUpperInvariant());
        var given = Encoding.UTF8.GetBytes((code ?? "").Trim().ToUpperInvariant());
        return CryptographicOperations.FixedTimeEquals(expected, given);
    }

    public const string Rejected = "Die uitnodigingscode klopt niet. Vraag de juiste code aan wie je uitnodigde.";
}
