using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Time.Testing;
using SkiaSharp;
using VoetbalQuiz.Server.Data;
using VoetbalQuiz.Server.Services;
using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Tests;

/// <summary>Close-up: de vervaging per stap, het ondertekende adres, de licentie en de vraag in de daily.</summary>
public sealed class CloseUpTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly FakeTimeProvider _clock;
    private readonly QuizService _quiz;
    private readonly string _me;

    public CloseUpTests()
    {
        _clock = _t.Clock;
        for (var i = 0; i < 12; i++)
        {
            var data = new CloseUpData($"Foto Speler {i}", [$"Speler{i}"], QuestionRules.CloseUpSpeler, $"x{i:00}k7q2m9p4t",
                $"Fotograaf {i}", "CC BY-SA 4.0", $"https://commons.wikimedia.org/wiki/File:Foto_Speler_{i}.jpg");
            var json = QuestionEngine.Serialize(data);
            _t.Db.QuizItems.Add(new QuizItem
            {
                Type = QuestionType.CloseUp, Key = QuestionEngine.KeyFor(QuestionType.CloseUp, json), Data = json, Status = PlayerStatus.Approved,
            });
        }
        var user = new AppUser { UserName = "sander" };
        _t.Db.Users.Add(user);
        _t.Db.SaveChanges();
        _me = user.Id;
        _quiz = _t.Quiz;
    }

    public void Dispose() => _t.Dispose();

    [Fact]
    public void Every_step_is_sharper_and_the_last_is_the_sharp_photo()
    {
        Assert.Equal(QuestionRules.RevealSteps, QuestionRules.CloseUpBlurs.Count);
        var blurs = Enumerable.Range(1, QuestionRules.RevealSteps).Select(s => QuestionRules.CloseUpBlur(s, 900)).ToList();
        Assert.Equal(blurs.OrderDescending(), blurs);
        Assert.Equal(0, blurs[^1]);
        Assert.True(blurs[0] > 20, "stap 1 toont enkel kleuren en vormen");
    }

    [Fact]
    public void A_step_every_five_seconds_and_five_points_less_per_step()
    {
        Assert.Equal(100, QuestionRules.CloseUpPointsAt(0, 0));
        Assert.Equal(95, QuestionRules.CloseUpPointsAt(QuestionRules.CloseUpStepSeconds + GameRules.LatencyGraceSeconds + 0.1, 0));
        Assert.Equal(80, QuestionRules.CloseUpPointsAt(999, 0)); // de scherpe foto
        Assert.Equal(80 - GameRules.WrongGuessPenalty, QuestionRules.CloseUpPointsAt(999, 1));
        Assert.Equal(QuestionRules.CloseUpStepSeconds, QuestionRules.StepSeconds(QuestionType.CloseUp));
    }

    [Fact]
    public void The_editor_refuses_a_bad_licence_a_named_id_and_a_missing_credit()
    {
        var good = new CloseUpData("Kevin De Bruyne", ["KDB"], QuestionRules.CloseUpSpeler, "k3x9q2m7p4t1",
            "Fotograaf", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:X.jpg");
        List<string> Problems(CloseUpData d) => QuestionEngine.Problems(QuestionType.CloseUp, QuestionEngine.Serialize(d));

        Assert.Empty(Problems(good));
        Assert.NotEmpty(Problems(good with { License = "CC BY-NC 2.0" }));
        Assert.NotEmpty(Problems(good with { Photo = "debruyne2015" })); // het antwoord in het adres
        Assert.NotEmpty(Problems(good with { Photo = "kort" }));
        Assert.NotEmpty(Problems(good with { Author = "" }));
        Assert.NotEmpty(Problems(good with { Kind = "club" }));
    }

    [Fact]
    public void The_same_player_on_another_photo_counts_as_a_spoiler_online() =>
        Assert.Equal(["kevin de bruyne"], QuestionEngine.SpoilerNames(QuestionType.CloseUp, QuestionEngine.Serialize(
            new CloseUpData("Kevin De Bruyne", [], QuestionRules.CloseUpSpeler, "k3x9q2m7p4t1", "F", "CC0", "https://x"))));

    /// <summary>
    /// De echte bank: elke close-up heeft een bestaande foto die groot genoeg is, een vrije licentie, een vermelding en een
    /// willekeurige id. Zo komt er nooit een kapotte afbeelding in de daily.
    /// </summary>
    [Fact]
    public void Every_close_up_in_the_bank_has_a_usable_photo_and_credit()
    {
        var file = Path.Combine(ServerContent.Root, "Data", "questions", "close-up.json");
        if (!File.Exists(file)) return;
        var photos = new CloseUpPhotos(ServerContent.Environment(), new MemoryCache(new MemoryCacheOptions()));
        var problems = new List<string>();
        foreach (var e in System.Text.Json.JsonSerializer.Deserialize<List<System.Text.Json.JsonElement>>(File.ReadAllText(file))!)
        {
            var d = QuestionEngine.Parse<CloseUpData>(e.GetRawText());
            problems.AddRange(QuestionEngine.Problems(QuestionType.CloseUp, QuestionEngine.Serialize(d)).Select(p => $"{d.Answer}: {p}"));
            if (photos.Size(d.Photo) is not { } size) problems.Add($"{d.Answer}: foto {d.Photo} ontbreekt in Data/photos");
            else if (Math.Max(size.Width, size.Height) < QuestionRules.CloseUpMinSize) problems.Add($"{d.Answer}: foto te klein ({size.Width}x{size.Height})");
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData("CC BY-SA 4.0", true)]
    [InlineData("CC BY 2.0", true)]
    [InlineData("CC0", true)]
    [InlineData("Public domain", true)]
    [InlineData("CC BY-NC-SA 4.0", false)]
    [InlineData("CC BY-ND 2.0", false)]
    [InlineData("Fair use", false)]
    [InlineData("", false)]
    public void Only_free_licences_that_allow_editing(string license, bool ok) =>
        Assert.Equal(ok, QuestionRules.CloseUpLicenseOk(license));

    [Fact]
    public void A_signed_address_only_opens_its_own_step()
    {
        var url = CloseUpPhotos.Url("abcd1234wxyz", 2);
        var signature = url.Split('/')[^1];
        Assert.True(CloseUpPhotos.Verify("abcd1234wxyz", 2, signature));
        Assert.False(CloseUpPhotos.Verify("abcd1234wxyz", 5, signature));
        Assert.False(CloseUpPhotos.Verify("abcd9999wxyz", 2, signature));
        Assert.False(CloseUpPhotos.Verify("../../secret", 2, signature));
    }

    [Fact]
    public async Task The_daily_shows_only_the_step_the_clock_released_and_the_credit_afterwards()
    {
        await _t.Admin.SaveScheduleAsync([new ScheduleDay(DayOfWeek.Saturday, QuestionType.CloseUp)]);
        var question = (await _quiz.GetOrCreateChallengeAsync(_quiz.Today)).Questions.Single(q => q.Number == 1);
        var data = QuestionEngine.Parse<CloseUpData>(question.QuizItem!.Data);
        string Url(int step) => CloseUpPhotos.Url(data.Photo, step);

        var start = await _quiz.StartAsync(_me, 1);
        Assert.Equal(Url(1), start.View!.Photo);
        Assert.Equal("Welke speler is dit?", start.View.Prompt);
        Assert.Null(start.Result);

        _clock.Advance(TimeSpan.FromSeconds(QuestionRules.CloseUpStepSeconds + 1));
        var later = await _quiz.GetStateAsync(_me, 1);
        Assert.Equal(Url(2), later.View!.Photo);

        var done = await _quiz.GuessAsync(_me, 1, data.Aliases[0]);
        Assert.Equal(100 - QuestionRules.CloseUpPointsPerStep, done.Result!.Points);
        Assert.Equal(new PhotoCredit(data.Author, data.License, data.Source), done.Result.Credit);
        Assert.Equal(Url(QuestionRules.RevealSteps), done.View!.Photo); // na afloop de scherpe foto
    }

    [Fact]
    public void The_server_blurs_and_shrinks_a_step_and_only_the_last_is_sharp()
    {
        var root = Path.Combine(Path.GetTempPath(), "closeup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Data", "photos"));
        try
        {
            // Links zwart, rechts wit: een harde rand in het midden.
            using (var bitmap = new SKBitmap(2000, 1000))
            {
                using var canvas = new SKCanvas(bitmap);
                canvas.Clear(SKColors.White);
                using var black = new SKPaint { Color = SKColors.Black };
                canvas.DrawRect(0, 0, 1000, 1000, black);
                using var image = SKImage.FromBitmap(bitmap);
                using var webp = image.Encode(SKEncodedImageFormat.Webp, 95);
                File.WriteAllBytes(Path.Combine(root, "Data", "photos", "q8w7e6r5t4y3.webp"), webp.ToArray());
            }
            var photos = new CloseUpPhotos(ServerContent.Environment(root), new MemoryCache(new MemoryCacheOptions()));
            Assert.Equal((2000, 1000), photos.Size("q8w7e6r5t4y3"));

            using var step1 = SKBitmap.Decode(photos.Render("q8w7e6r5t4y3", 1));
            Assert.Equal((CloseUpPhotos.MaxBlurredSize, CloseUpPhotos.MaxBlurredSize / 2), (step1.Width, step1.Height));
            // Net naast de rand is het wazig grijs, niet zwart.
            Assert.InRange((int)step1.GetPixel(step1.Width / 2 - 8, step1.Height / 2).Red, 40, 215);

            using var sharp = SKBitmap.Decode(photos.Render("q8w7e6r5t4y3", QuestionRules.RevealSteps));
            Assert.Equal((CloseUpPhotos.MaxOutputSize, CloseUpPhotos.MaxOutputSize / 2), (sharp.Width, sharp.Height));
            Assert.InRange((int)sharp.GetPixel(sharp.Width / 2 - 8, sharp.Height / 2).Red, 0, 30);

            Assert.Null(photos.Render("zz9zz9zz9zz9", 1));

            // De opwarmer kent de foto (en enkel geldige id's).
            File.WriteAllBytes(Path.Combine(root, "Data", "photos", "De-Bruyne.webp"), [1, 2, 3]);
            Assert.Equal(["q8w7e6r5t4y3"], photos.All());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// Regressie (melding 23/11: de eerste foto laadde niet, de klok liep wel): de sleutel van het foto-adres hangt af van
    /// een vast geheim, zodat een herstart of een tweede instantie het adres dat de speler al kreeg nog aanvaardt.
    /// </summary>
    [Fact]
    public void The_signing_key_survives_a_restart()
    {
        Assert.Equal(CloseUpPhotos.DeriveKey("Host=db;Password=x"), CloseUpPhotos.DeriveKey("Host=db;Password=x"));
        Assert.NotEqual(CloseUpPhotos.DeriveKey("Host=db;Password=x"), CloseUpPhotos.DeriveKey("Host=db;Password=y"));
        Assert.Equal(32, CloseUpPhotos.DeriveKey("geheim").Length);
    }

    /// <summary>De opwarmer zet stap 1 van elke foto klaar, zodat de eerste speler na een herstart niet op het vervagen wacht.</summary>
    [Fact]
    public async Task The_warmup_renders_step_one_of_every_photo()
    {
        var root = Directory.CreateTempSubdirectory("closeup-warmup").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Data", "photos"));
            using (var bitmap = new SKBitmap(600, 400))
            {
                using var canvas = new SKCanvas(bitmap);
                canvas.Clear(SKColors.SeaGreen);
                using var image = SKImage.FromBitmap(bitmap);
                using var webp = image.Encode(SKEncodedImageFormat.Webp, 80);
                File.WriteAllBytes(Path.Combine(root, "Data", "photos", "a1b2c3d4e5f6.webp"), webp.ToArray());
            }
            var cache = new MemoryCache(new MemoryCacheOptions());
            var photos = new CloseUpPhotos(ServerContent.Environment(root), cache);
            var warmup = new CloseUpWarmup(photos, Microsoft.Extensions.Logging.Abstractions.NullLogger<CloseUpWarmup>.Instance);

            await warmup.StartAsync(CancellationToken.None);
            await warmup.ExecuteTask!;

            Assert.True(cache.TryGetValue("closeup:a1b2c3d4e5f6:1", out byte[]? step1));
            Assert.NotEmpty(step1!);
            Assert.False(cache.TryGetValue("closeup:a1b2c3d4e5f6:2", out _));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
