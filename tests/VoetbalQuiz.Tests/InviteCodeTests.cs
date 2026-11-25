using Microsoft.Extensions.Configuration;
using VoetbalQuiz.Server.Services;

namespace VoetbalQuiz.Tests;

public class InviteCodeTests
{
    private static IConfiguration Config(string? code) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { [InviteCode.ConfigKey] = code })
        .Build();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Without_a_configured_code_registration_is_open(string? configured)
    {
        Assert.False(InviteCode.IsRequired(Config(configured)));
        Assert.True(InviteCode.Accepts(Config(configured), null));
    }

    [Theory]
    [InlineData("RODE-DUIVELS", true)]
    [InlineData(" rode-duivels ", true)]
    [InlineData("RODE-DUIVEL", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void With_a_configured_code_only_that_code_is_accepted(string? given, bool accepted)
    {
        var config = Config("Rode-Duivels");
        Assert.True(InviteCode.IsRequired(config));
        Assert.Equal(accepted, InviteCode.Accepts(config, given));
    }
}
