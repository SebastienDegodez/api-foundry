using System.Diagnostics;
using System.Security.Claims;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// What a call costs when the journal of the personal tokens is long (A6.4, file mode): every call reads it whole, so a script that
/// creates and revokes tokens in a loop must not slow the calls of everybody more than its lines do.
/// </summary>
public sealed class ManyPersonalTokensTest : IDisposable
{
    private const int Tokens = 40_000;

    /// <summary>One reading takes less than 1 s, and took 29 s when each revocation searched all the tokens: wide of both.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(5);

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-many-personal-tokens-");

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public async Task Finding_a_token_among_many_revoked_ones_takes_a_time_in_proportion_to_the_lines()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["foundry:decisions:directory"] = folder.FullName }).Build();
        await using var services = new ServiceCollection().AddAccessModule(configuration).AddPersonalTokensModule(configuration, _ => new ClaimsPrincipal(), _ => null).BuildServiceProvider();
        var tokens = services.GetRequiredService<IPersonalTokenRepository>();
        await tokens.AddAsync(Created(Guid.Empty, "f"), Stop);
        await tokens.SaveAsync(Created(Guid.Empty, "f").Revoked(new TokenRevocation("Nadia", Noon)), Stop);
        await RepeatAsync();

        var watch = Stopwatch.StartNew();
        var last = await tokens.FindAsync(new TokenFingerprint($"f{Tokens}"), Stop);

        Assert.Equal("Nadia", last!.Revocation!.Person);
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Longest);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static DateTimeOffset Noon => new(2027, 1, 14, 12, 0, 0, TimeSpan.Zero);

    private static PersonalToken Created(Guid id, string fingerprint) => new(
        new TokenKey(new PersonalTokenId(id), new TokenFingerprint(fingerprint)),
        new TokenGrant(new TokenLabel(new PersonId("https://id.acme.example", "7f3c"), TokenName.Named("poste de Karim")!),
            new TokenTerms(new TokenScope(new TeamSpaceId("checkout"), TokenAbility.Reading), new TokenValidity(Noon, new DateOnly(2027, 2, 11)))));

    /// <summary>The two lines Foundry just wrote, for as many other tokens: all of them created, then all of them revoked.</summary>
    private async Task RepeatAsync()
    {
        var journal = Path.Combine(folder.FullName, ".access", "personal-tokens.jsonl");
        var written = await File.ReadAllLinesAsync(journal, Stop);
        var numbers = Enumerable.Range(1, Tokens).ToList();
        string IdOf(int number) => new Guid(number, 0, 0, new byte[8]).ToString();
        await File.AppendAllLinesAsync(journal,
            [
                .. numbers.Select(number => written[0].Replace(Guid.Empty.ToString(), IdOf(number), StringComparison.Ordinal).Replace("\"f\"", $"\"f{number}\"", StringComparison.Ordinal)),
                .. numbers.Select(number => written[1].Replace(Guid.Empty.ToString(), IdOf(number), StringComparison.Ordinal)),
            ], Stop);
    }
}
