using System.Globalization;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// The audits of a team space and the repository its git audits were read from change together (E1.9, §11 Isolation):
/// only the git source replaces that repository, so that a git audit is always checked against the one it came from.
/// They survive a restart and every replica sharing the directory sees the same ones (§11 Scalability). Real temporary
/// directories, no double.
/// </summary>
public sealed class FileContractAuditsTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName Former = new(Forge.GitHub, "payments/order-api");
    private static readonly RepositoryName Declared = new(Forge.GitHub, "payments/payment-api");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-audits-").FullName;
    private readonly List<string> skipped = [];
    private readonly FileContractAudits audits;

    public FileContractAuditsTests() => audits = Store();

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task AGitAuditKeepsTheRepositoryItWasReadFromUntilGitAnswersAgain()
    {
        await audits.ReplaceAsync(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")], TestContext.Current.CancellationToken);
        await audits.ReplaceAsync(Payments, SourceKind.Microcks, null, [Audited(SourceKind.Microcks, "Order API-1.0.yaml")], TestContext.Current.CancellationToken);

        Assert.Equal(Former, (await audits.KeptAsync(Payments, TestContext.Current.CancellationToken)).ReadFrom);
        Assert.Equal(["git:order.yaml", "microcks:Order API-1.0.yaml"], (await Keys()));

        await audits.ReplaceAsync(Payments, SourceKind.Git, Declared, [Audited(SourceKind.Git, "pay.yaml")], TestContext.Current.CancellationToken);

        Assert.Equal(Declared, (await audits.KeptAsync(Payments, TestContext.Current.CancellationToken)).ReadFrom);
        Assert.Equal(["microcks:Order API-1.0.yaml", "git:pay.yaml"], (await Keys()));
    }

    [Fact]
    public async Task GitAnsweringWithoutARepositoryForgetsItsAuditsAndTheRepository()
    {
        await audits.ReplaceAsync(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")], TestContext.Current.CancellationToken);

        await audits.ReplaceAsync(Payments, SourceKind.Git, null, [], TestContext.Current.CancellationToken);

        Assert.Null((await audits.KeptAsync(Payments, TestContext.Current.CancellationToken)).ReadFrom);
        Assert.Empty((await Keys()));
        Assert.Null((await audits.KeptAsync(new TeamSpaceId("claims-team"), TestContext.Current.CancellationToken)).ReadFrom);
        Assert.Empty((await audits.KeptAsync(new TeamSpaceId("claims-team"), TestContext.Current.CancellationToken)).Audits);
    }

    [Fact]
    public async Task TheAuditsAndTheirFindingsSurviveARestart()
    {
        var audited = Audited(SourceKind.Git, "order.yaml");
        Assert.NotEmpty(audited.Audit.Report.Findings.Values);
        await audits.ReplaceAsync(Payments, SourceKind.Git, Former, [audited], TestContext.Current.CancellationToken);

        var kept = (await Store().KeptAsync(Payments, TestContext.Current.CancellationToken));

        Assert.Equal([audited], kept.Audits);
        Assert.Equal(Former, kept.ReadFrom);
    }

    [Fact]
    public async Task ATeamRulesetWithItsDisabledRulesSurvivesARestartWithoutRepository()
    {
        var foundry = Audited(SourceKind.Microcks, "Order API-1.0.yaml");
        var team = new ContractAudited(new ContractAudit(foundry.Audit.Contract,
            new AuditReport(new AuditedRuleset(new RuleIdentity("payments-team", 3),
                new DisabledRules([new RuleIdentity("audit.examples", 1)])), foundry.Audit.Report.Findings)),
            foundry.AuditedAt);
        await audits.ReplaceAsync(Payments, SourceKind.Microcks, null, [team], TestContext.Current.CancellationToken);

        var kept = (await Store().KeptAsync(Payments, TestContext.Current.CancellationToken));

        Assert.Equal([team], kept.Audits);
        Assert.Null(kept.ReadFrom);
    }

    [Fact]
    public async Task TwoReplicasSharingTheDirectoryKeepEachOthersAudits()
    {
        var other = Store();

        await audits.ReplaceAsync(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")], TestContext.Current.CancellationToken);
        await other.ReplaceAsync(Payments, SourceKind.Microcks, null, [Audited(SourceKind.Microcks, "Order API-1.0.yaml")], TestContext.Current.CancellationToken);

        Assert.Equal(["git:order.yaml", "microcks:Order API-1.0.yaml"], (await Keys()));
        Assert.Equal(Former, (await other.KeptAsync(Payments, TestContext.Current.CancellationToken)).ReadFrom);
    }

    [Fact]
    public async Task ConcurrentAuditsOfTwoSourcesLoseNothing()
    {
        await Task.WhenAll(Enumerable.Range(0, 20).Select(async index =>
        {
            var source = index % 2 == 0 ? SourceKind.Git : SourceKind.Microcks;
            await Store().ReplaceAsync(Payments, source, source == SourceKind.Git ? Former : null, [Audited(source, "contract.yaml")], TestContext.Current.CancellationToken);
        }));

        Assert.Equal(["git:contract.yaml", "microcks:contract.yaml"], (await Keys()).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task AnUnreadableDocumentCountsAsNoAuditUntilTheNextOne()
    {
        var file = Path.Combine(directory, Payments.Value, "audits.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "{\"audits\": [{\"api\": ");

        var kept = (await audits.KeptAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(kept.Audits);
        Assert.Null(kept.ReadFrom);
        Assert.Single(skipped);

        await audits.ReplaceAsync(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")], TestContext.Current.CancellationToken);

        Assert.Equal(["git:order.yaml"], (await Keys()));
    }

    [Theory]
    [InlineData("{\"audits\":[],\"repository\":{\"forge\":\"GITLAB\",\"name\":\"payments/order-api\"}}")]
    [InlineData("{\"audits\":[{\"api\":\"Order API\",\"version\":\"1.0\",\"source\":\"FTP\",\"artifact\":\"a.yaml\",\"ruleset\":{\"id\":\"foundry\",\"version\":1},\"disabled\":[],\"findings\":[],\"auditedAt\":\"2026-12-05T09:30:00Z\"}]}")]
    [InlineData("{\"repository\":null}")]
    public async Task ADocumentALaterVersionWroteCountsAsNoAudit(string document)
    {
        var file = Path.Combine(directory, Payments.Value, "audits.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, document);

        Assert.Empty((await audits.KeptAsync(Payments, TestContext.Current.CancellationToken)).Audits);
        Assert.Single(skipped);
    }

    [Fact]
    public async Task ADocumentThatCannotBeReadIsRefused()
    {
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value, "audits.json"));

        await Assert.ThrowsAnyAsync<Exception>(async () => await audits.KeptAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnAuditsFolderLinkedOutsideTheStoreIsRefused()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), outside);

            await Assert.ThrowsAsync<IOException>(async () => await audits.ReplaceAsync(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")], TestContext.Current.CancellationToken));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task AnAuditsFolderLinkedOutsideTheStoreIsNeverRead()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            await audits.ReplaceAsync(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")], TestContext.Current.CancellationToken);
            File.Copy(Path.Combine(directory, Payments.Value, "audits.json"), Path.Combine(outside, "audits.json"));
            Directory.Delete(Path.Combine(directory, Payments.Value), recursive: true);
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), outside);

            await Assert.ThrowsAsync<IOException>(async () => await audits.KeptAsync(Payments, TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ABlankDirectoryIsRefused(string blank)
    {
        Assert.ThrowsAny<ArgumentException>(() => new FileContractAudits(blank));
    }

    [Theory]
    [InlineData("Replace", "teamSpaceId")]
    [InlineData("Replace", "source")]
    [InlineData("Replace", "audited")]
    [InlineData("Kept", "teamSpaceId")]
    public async Task EveryArgumentIsRequired(string member, string parameter)
    {
        Func<Task> call = (member, parameter) switch
        {
            ("Replace", "teamSpaceId") => async () => await audits.ReplaceAsync(null!, SourceKind.Git, Former, [], TestContext.Current.CancellationToken),
            ("Replace", "source") => async () => await audits.ReplaceAsync(Payments, null!, Former, [], TestContext.Current.CancellationToken),
            ("Replace", _) => async () => await audits.ReplaceAsync(Payments, SourceKind.Git, Former, null!, TestContext.Current.CancellationToken),
            _ => async () => await audits.KeptAsync(null!, TestContext.Current.CancellationToken),
        };

        await Assert.ThrowsAsync<ArgumentNullException>(parameter, call);
    }

    private FileContractAudits Store() => new(directory, message => { lock (skipped) { skipped.Add(message); } });

    private async Task<IEnumerable<string>> Keys() => [.. (await audits.KeptAsync(Payments, TestContext.Current.CancellationToken)).Audits.Select(audited => audited.Key())];

    private static ContractAudited Audited(SourceKind source, string artifact)
    {
        var outline = new YamlContractOutlines().Outline("openapi: 3.0.3\ninfo:\n  title: Order API\n  version: '1.0'\npaths:\n  /orders:\n"
            + "    post:\n      responses:\n        '201':\n          description: Created\n");
        return new ContractAudited(
            new ContractAudit(new AuditedContract(outline.Api, new ContractOrigin(source, artifact)), Ruleset.Foundry().Audit(outline)),
            DateTimeOffset.Parse("2026-12-05T09:30:00.123Z", CultureInfo.InvariantCulture));
    }
}
