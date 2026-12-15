using Foundry.Application.Shared;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.ApiOwnerships;

/// <summary>The reader of Microcks: its logged texts, its address and its service account.</summary>
public sealed class MicrocksReaderTests
{
    private const string Secret = "foundry-reader-secret";

    // An importer name read from Microcks never forges a log line: every control character, and every Unicode line or
    // paragraph separator, becomes a ?
    [Fact]
    public void Replaces_every_control_character_of_a_name()
    {
        string[] names =
        [
            "Shop API importer", "evil\r\nWARNING forged line", "tab\there", "escape\u001b[31m", "next" + (char)0x85 + "line",
            "sep" + (char)0x2028 + "and" + (char)0x2029, "delete\u007f", "Équipe Paiements",
        ];

        Assert.Equal(
            ["Shop API importer", "evil??WARNING forged line", "tab?here", "escape?[31m", "next?line", "sep?and?", "delete?", "Équipe Paiements"],
            names.Select(LoggedText.Printable));
    }

    // A Microcks served under a base path keeps that base path in every API call.
    [Theory]
    [InlineData("https://tools.example/microcks", "https://tools.example/microcks/api/services?page=0")]
    [InlineData("https://tools.example/microcks/", "https://tools.example/microcks/api/services?page=0")]
    [InlineData("http://microcks.microcks:8080", "http://microcks.microcks:8080/api/services?page=0")]
    public void The_base_path_of_the_configured_URL_is_kept(string configured, string expected) =>
        Assert.Equal(new Uri(expected), new MicrocksAddress(new Uri(configured)).Of("/api/services?page=0"));

    [Fact]
    public void The_text_of_the_service_account_never_shows_the_secret()
    {
        var account = new MicrocksServiceAccount(new Uri("https://sso.example.com/realms/microcks/protocol/openid-connect/token"), "foundry-reader", Secret);

        Assert.DoesNotContain(Secret, account.ToString(), StringComparison.Ordinal);
        Assert.Contains("foundry-reader", account.ToString(), StringComparison.Ordinal);
    }

    // The client secret only goes to a token endpoint over HTTPS; plain HTTP is accepted on the loopback interface only.
    [Theory]
    [InlineData("https://sso.example.com/realms/microcks/protocol/openid-connect/token")]
    [InlineData("http://localhost:8180/realms/microcks/protocol/openid-connect/token")]
    [InlineData("http://127.0.0.1:8180/realms/microcks/protocol/openid-connect/token")]
    public void A_secret_goes_over_HTTPS_or_to_the_loopback_interface(string endpoint) =>
        Assert.Equal(Secret, new MicrocksServiceAccount(new Uri(endpoint), "foundry-reader", Secret).ClientSecret);

    [Fact]
    public void A_secret_never_goes_over_plain_HTTP_to_another_host() =>
        Assert.Throws<ArgumentException>(() => new MicrocksServiceAccount(new Uri("http://sso.example.com/token"), "foundry-reader", Secret));
}
