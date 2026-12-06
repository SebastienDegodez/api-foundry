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
    public void AGitAuditKeepsTheRepositoryItWasReadFromUntilGitAnswersAgain()
    {
        audits.Replace(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")]);
        audits.Replace(Payments, SourceKind.Microcks, null, [Audited(SourceKind.Microcks, "Order API-1.0.yaml")]);

        Assert.Equal(Former, audits.Kept(Payments).ReadFrom);
        Assert.Equal(["git:order.yaml", "microcks:Order API-1.0.yaml"], Keys());

        audits.Replace(Payments, SourceKind.Git, Declared, [Audited(SourceKind.Git, "pay.yaml")]);

        Assert.Equal(Declared, audits.Kept(Payments).ReadFrom);
        Assert.Equal(["microcks:Order API-1.0.yaml", "git:pay.yaml"], Keys());
    }

    [Fact]
    public void GitAnsweringWithoutARepositoryForgetsItsAuditsAndTheRepository()
    {
        audits.Replace(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")]);

        audits.Replace(Payments, SourceKind.Git, null, []);

        Assert.Null(audits.Kept(Payments).ReadFrom);
        Assert.Empty(Keys());
        Assert.Null(audits.Kept(new TeamSpaceId("claims-team")).ReadFrom);
        Assert.Empty(audits.Kept(new TeamSpaceId("claims-team")).Audits);
    }

    [Fact]
    public void TheAuditsAndTheirFindingsSurviveARestart()
    {
        var audited = Audited(SourceKind.Git, "order.yaml");
        Assert.NotEmpty(audited.Audit.Report.Findings.Values);
        audits.Replace(Payments, SourceKind.Git, Former, [audited]);

        var kept = Store().Kept(Payments);

        Assert.Equal([audited], kept.Audits);
        Assert.Equal(Former, kept.ReadFrom);
    }

    [Fact]
    public void ATeamRulesetWithItsDisabledRulesSurvivesARestartWithoutRepository()
    {
        var foundry = Audited(SourceKind.Microcks, "Order API-1.0.yaml");
        var team = new ContractAudited(new ContractAudit(foundry.Audit.Contract,
            new AuditReport(new AuditedRuleset(new RuleIdentity("payments-team", 3),
                new DisabledRules([new RuleIdentity("audit.examples", 1)])), foundry.Audit.Report.Findings)),
            foundry.AuditedAt);
        audits.Replace(Payments, SourceKind.Microcks, null, [team]);

        var kept = Store().Kept(Payments);

        Assert.Equal([team], kept.Audits);
        Assert.Null(kept.ReadFrom);
    }

    [Fact]
    public void TwoReplicasSharingTheDirectoryKeepEachOthersAudits()
    {
        var other = Store();

        audits.Replace(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")]);
        other.Replace(Payments, SourceKind.Microcks, null, [Audited(SourceKind.Microcks, "Order API-1.0.yaml")]);

        Assert.Equal(["git:order.yaml", "microcks:Order API-1.0.yaml"], Keys());
        Assert.Equal(Former, other.Kept(Payments).ReadFrom);
    }

    [Fact]
    public void ConcurrentAuditsOfTwoSourcesLoseNothing()
    {
        Parallel.For(0, 20, index =>
        {
            var source = index % 2 == 0 ? SourceKind.Git : SourceKind.Microcks;
            Store().Replace(Payments, source, source == SourceKind.Git ? Former : null, [Audited(source, "contract.yaml")]);
        });

        Assert.Equal(["git:contract.yaml", "microcks:contract.yaml"], Keys().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AnUnreadableDocumentCountsAsNoAuditUntilTheNextOne()
    {
        var file = Path.Combine(directory, Payments.Value, "audits.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "{\"audits\": [{\"api\": ");

        var kept = audits.Kept(Payments);
        Assert.Empty(kept.Audits);
        Assert.Null(kept.ReadFrom);
        Assert.Single(skipped);

        audits.Replace(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")]);

        Assert.Equal(["git:order.yaml"], Keys());
    }

    [Theory]
    [InlineData("{\"audits\":[],\"repository\":{\"forge\":\"GITLAB\",\"name\":\"payments/order-api\"}}")]
    [InlineData("{\"audits\":[{\"api\":\"Order API\",\"version\":\"1.0\",\"source\":\"FTP\",\"artifact\":\"a.yaml\",\"ruleset\":{\"id\":\"foundry\",\"version\":1},\"disabled\":[],\"findings\":[],\"auditedAt\":\"2026-12-05T09:30:00Z\"}]}")]
    [InlineData("{\"repository\":null}")]
    public void ADocumentALaterVersionWroteCountsAsNoAudit(string document)
    {
        var file = Path.Combine(directory, Payments.Value, "audits.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, document);

        Assert.Empty(audits.Kept(Payments).Audits);
        Assert.Single(skipped);
    }

    [Fact]
    public void ADocumentThatCannotBeReadIsRefused()
    {
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value, "audits.json"));

        Assert.ThrowsAny<Exception>(() => audits.Kept(Payments));
    }

    [Fact]
    public void AnAuditsFolderLinkedOutsideTheStoreIsRefused()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), outside);

            Assert.Throws<IOException>(() => audits.Replace(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")]));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public void AnAuditsFolderLinkedOutsideTheStoreIsNeverRead()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            audits.Replace(Payments, SourceKind.Git, Former, [Audited(SourceKind.Git, "order.yaml")]);
            File.Copy(Path.Combine(directory, Payments.Value, "audits.json"), Path.Combine(outside, "audits.json"));
            Directory.Delete(Path.Combine(directory, Payments.Value), recursive: true);
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), outside);

            Assert.Throws<IOException>(() => audits.Kept(Payments));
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
    public void EveryArgumentIsRequired(string member, string parameter)
    {
        Action call = (member, parameter) switch
        {
            ("Replace", "teamSpaceId") => () => audits.Replace(null!, SourceKind.Git, Former, []),
            ("Replace", "source") => () => audits.Replace(Payments, null!, Former, []),
            ("Replace", _) => () => audits.Replace(Payments, SourceKind.Git, Former, null!),
            _ => () => audits.Kept(null!),
        };

        Assert.Throws<ArgumentNullException>(parameter, call);
    }

    private FileContractAudits Store() => new(directory, message => { lock (skipped) { skipped.Add(message); } });

    private IEnumerable<string> Keys() => [.. audits.Kept(Payments).Audits.Select(audited => audited.Key())];

    private static ContractAudited Audited(SourceKind source, string artifact)
    {
        var outline = new YamlContractOutlines().Outline("openapi: 3.0.3\ninfo:\n  title: Order API\n  version: '1.0'\npaths:\n  /orders:\n"
            + "    post:\n      responses:\n        '201':\n          description: Created\n");
        return new ContractAudited(
            new ContractAudit(new AuditedContract(outline.Api, new ContractOrigin(source, artifact)), Ruleset.Foundry().Audit(outline)),
            DateTimeOffset.Parse("2026-12-05T09:30:00.123Z", CultureInfo.InvariantCulture));
    }
}
