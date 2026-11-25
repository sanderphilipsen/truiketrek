using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using SkiaSharp;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// Close-up: de foto's in Data/photos (één WebP per foto, met een willekeurige id als naam) en hun wazige versies per stap.
/// De client krijgt enkel het adres van de stap die de klok vrijgaf (<see cref="Url"/>). Dat adres is ondertekend: wie de
/// id van de foto kent, kan er nog geen scherpere stap mee opvragen. Vervagen gebeurt hier, nooit in de browser: een
/// CSS-vervaging zou de scherpe foto meesturen.
/// </summary>
public sealed partial class CloseUpPhotos(IWebHostEnvironment env, IMemoryCache cache)
{
    /// <summary>
    /// De sleutel van de handtekening. Zonder geheim (in tests) is hij willekeurig per proces. De app roept bij het opstarten
    /// <see cref="UseSecret"/> aan, zodat een adres een herstart of deploy overleeft en elke instantie het aanvaardt: anders
    /// gaf een herstart midden in een vraag een 404 op de foto die de speler net kreeg.
    /// </summary>
    private static byte[] Key = RandomNumberGenerator.GetBytes(32);

    /// <summary>Leidt de sleutel af uit een vast geheim (CloseUp:SigningKey, anders de verbindingsstring met de database).</summary>
    public static void UseSecret(string? secret)
    {
        if (!string.IsNullOrEmpty(secret)) Key = DeriveKey(secret);
    }

    /// <summary>Altijd dezelfde sleutel voor hetzelfde geheim; een eigen label, zodat hij niets anders met dat geheim deelt.</summary>
    public static byte[] DeriveKey(string secret) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(secret), 32, info: "VoetbalQuiz close-up foto-adres"u8.ToArray());

    /// <summary>De scherpe foto is hoogstens zo breed of hoog: genoeg voor een gsm, ook met een scherm met hoge resolutie.</summary>
    public const int MaxOutputSize = 900;

    /// <summary>
    /// Een wazige stap is hoogstens zo groot: er valt toch geen detail te zien, en hoe minder pixels, hoe minder er met
    /// verscherpen terug te halen valt. De browser vergroot hem tot dezelfde maat als de scherpe foto.
    /// </summary>
    public const int MaxBlurredSize = 450;

    private const int Quality = 80;

    /// <summary>Het adres van stap <paramref name="step"/> (1..<see cref="QuestionRules.RevealSteps"/>).</summary>
    public static string Url(string photo, int step) => $"/api/photos/{photo}/{step}/{Sign(photo, step)}";

    public static bool IsValidId(string? photo) => photo is not null && IdPattern().IsMatch(photo);

    public static bool Verify(string photo, int step, string signature) =>
        IsValidId(photo) && step is >= 1 and <= QuestionRules.RevealSteps
        && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Sign(photo, step)), Encoding.ASCII.GetBytes(signature));

    private static string Sign(string photo, int step) =>
        Base64Url(HMACSHA256.HashData(Key, Encoding.UTF8.GetBytes($"{photo}:{step}")).AsSpan(0, 16));

    private static string Base64Url(ReadOnlySpan<byte> bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>
    /// Een foto-id is precies 12 willekeurige kleine letters en cijfers (zo maakt het importscript ze): een naam als
    /// "debruyne2015" zou het antwoord in het adres zetten.
    /// </summary>
    [GeneratedRegex("^[a-z0-9]{12}$")]
    private static partial Regex IdPattern();

    private string PathOf(string photo) => Path.Combine(env.ContentRootPath, "Data", "photos", photo + ".webp");

    /// <summary>De id's van alle foto's in Data/photos.</summary>
    public IEnumerable<string> All()
    {
        var dir = Path.Combine(env.ContentRootPath, "Data", "photos");
        return Directory.Exists(dir)
            ? Directory.EnumerateFiles(dir, "*.webp").Select(Path.GetFileNameWithoutExtension).OfType<string>().Where(IsValidId)
            : [];
    }

    public bool Exists(string photo) => IsValidId(photo) && File.Exists(PathOf(photo));

    /// <summary>Breedte en hoogte van de foto, of null als ze niet bestaat of niet te lezen valt.</summary>
    public (int Width, int Height)? Size(string photo)
    {
        if (!Exists(photo)) return null;
        using var codec = SKCodec.Create(PathOf(photo));
        return codec is null ? null : (codec.Info.Width, codec.Info.Height);
    }

    /// <summary>
    /// Stap <paramref name="step"/> als WebP (wazig, of scherp bij de laatste stap), of null als de foto niet bestaat.
    /// Stap 1 is wat elke speler eerst ziet en is klein (hoogstens <see cref="MaxBlurredSize"/> px): die blijft in het geheugen,
    /// zodat de eerste aanvraag nooit op het vervagen wacht (zie <see cref="CloseUpWarmup"/>). De andere stappen een uur.
    /// </summary>
    public byte[]? Render(string photo, int step) =>
        !Exists(photo) ? null : cache.GetOrCreate($"closeup:{photo}:{step}", entry =>
        {
            if (step == 1) entry.Priority = CacheItemPriority.NeverRemove;
            else entry.SlidingExpiration = TimeSpan.FromHours(1);
            using var source = SKBitmap.Decode(PathOf(photo));
            if (source is null)
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(1); // een kapot bestand niet een uur onthouden
                return null;
            }
            var longSide = QuestionRules.CloseUpBlur(step, 1) > 0 ? MaxBlurredSize : MaxOutputSize;
            var scale = Math.Min(1, (double)longSide / Math.Max(source.Width, source.Height));
            var info = new SKImageInfo(Math.Max(1, (int)Math.Round(source.Width * scale)), Math.Max(1, (int)Math.Round(source.Height * scale)));
            using var surface = SKSurface.Create(info);
            var sigma = (float)QuestionRules.CloseUpBlur(step, Math.Max(info.Width, info.Height));
            // Clamp: de rand neemt de kleur van de foto over in plaats van naar zwart te vervagen.
            using var blur = sigma > 0 ? SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp) : null;
            using var paint = new SKPaint { ImageFilter = blur };
            using var image = SKImage.FromBitmap(source);
            surface.Canvas.DrawImage(image, SKRect.Create(info.Width, info.Height), new SKSamplingOptions(SKCubicResampler.Mitchell), paint);
            using var result = surface.Snapshot();
            using var data = result.Encode(SKEncodedImageFormat.Webp, Quality);
            return data.ToArray();
        });
}
