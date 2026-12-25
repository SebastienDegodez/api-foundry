// Bindings of api-page-tabs.feature: what Foundry serves to the page of an API by tabs, at the use-case level (EP-001-S24,
// FR-102, FR-104). A pass of the projection (ProjectCatalogueUseCase, then ProjectApiExamplesUseCase and
// ProjectApiOperationsUseCase) lists the API, keeps on its entry its divergences counted by operation and the examples a
// merged pull request delivered (the delivered examples journal of the team, written by the Given steps), and beside it
// its operations, those Microcks serves for an Events API among them; Karim reads the page of the API
// (ReadApiOperationUseCase). By the test placement rules of the repository (AGENTS.md: Foundry.UnitTest runs no container),
// Microcks, the counts of the traffic and the stores of the catalogue are the in-memory doubles of CatalogueSources; the
// real Microcks is read by the walking skeleton of Foundry.IntegrationTest. The summary of the last audit is the one
// EP-001-S03 keeps on the entry, set on the catalogue the pass kept. The clocks are fixed; the dates are read in UTC.
using Foundry.UnitTest.ApiAssignments;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.DeliveredExamples;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "api-page-tabs")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ApiPageTabsSteps : IDisposable
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";
    private const string TeamRule = "team rule";
    private const string Journal = "delivered-examples.jsonl";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "api-operations");

    /// <summary>The key of each operation of acme-payments 2.3.0, as its contract writes it.</summary>
    private static readonly Dictionary<string, string> Keys = new()
    {
        ["refunds.create"] = "POST /refunds",
        ["payments.capture"] = "POST /payments/{paymentId}/capture",
    };

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-api-page-tabs-");
    private readonly CatalogueSources sources = new();
    private readonly InstanceClock clock = new();
    private readonly StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiExamplesUseCase projectExamples;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private ApiIdentity api = ApiIdentity.Of("acme-payments", "2.3.0");
    private string team = string.Empty;
    private int pullRequests;
    private CatalogueAudit? audit;
    private ApiOperationViewModel? page;

    public ApiPageTabsSteps()
    {
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader(), Assigned.Nothing))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                        new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                sources),
            sources,
            clock,
            NoProposedApis.Instance);
        projectExamples = new ProjectApiExamplesUseCase(
            sources, new ProposalMergedExamples(new MergedExampleList(new FileDeliveredExamplesJournal(shared.FullName), new InMemoryMicrocksReadings())));
        projectOperations = new ProjectApiOperationsUseCase(
            sources,
            new PublishedContractTexts(
                new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), new EventOperationsOfDesign(sources)),
            sources,
            sources,
            NoExampleRequests.Instance);
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^l'API (\S+) (\S+), de (\S+), importée dans Microcks$")]
    public void AnApiOfATeamImported(string name, string version, string owner)
    {
        (api, team) = (ApiIdentity.Of(name, version), owner);
        Bind(owner, name);
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, owner + "/" + name)], []));
        var contract = $"{name}-{version}.yaml";
        sources.Hold(api, new ContractDocument(contract, File.ReadAllText(Path.Combine(Contracts, contract))));
        Directory.CreateDirectory(Path.Combine(shared.FullName, owner));
    }

    [Given(@"^l'API Événements (\S+) (\S+), de (\S+), dont Microcks sert les opérations « (.+) » et « (.+) »$")]
    public void AnEventsApiOfATeamServing(string name, string version, string owner, string first, string second)
    {
        (api, team) = (ApiIdentity.Of(name, version), owner);
        Bind(owner, name);
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, owner + "/" + name)], []) { Protocol = ImportedApiProtocol.Events });
        sources.Serve(api, [first, second]);
    }

    [Given(@"^« (\S+) » de (\S+) relu par (.+) le " + Day + " et livré$")]
    public void AnExampleReviewedAndDelivered(string example, string operation, string reviewer, string day) =>
        Deliver(operation, example, reviewer, day + "T09:00:00Z", day + "T16:00:00Z");

    [Given(@"^« (\S+) » de (\S+) livré après acceptation par la règle automatique de (\S+)$")]
    public void AnExampleOfTheTeamRule(string example, string operation, string owner)
    {
        Assert.Equal(team, owner);
        Deliver(operation, example, TeamRule, null, "2026-12-08T17:00:00Z");
    }

    [Given(@"^le dernier audit d'\S+, du " + Day + " à " + Time + @", compte (\d+) erreurs et (\d+) avertissements, dont la règle « \S+ » en erreur sur \S+$")]
    public void TheLastAuditCounted(string day, string time, int errors, int warnings) =>
        audit = CatalogueAudit.Succeeded(new AuditedPrint("sha256:" + api.Name.Value), new FindingCounts(errors, warnings), At(day, time));

    [Given(@"^le trafic de recette d'\S+ compté jusqu'au " + Day + " à " + Time
        + @" montre (\d+) écart cassant sur (\S+) et (\d+) écarts non cassants sur (\S+), dont (\d+) accepté par \S+$")]
    public void TheTrafficShowsDivergences(string day, string time, int breaking, string breakingOperation, int nonBreaking, string nonBreakingOperation, int accepted) =>
        sources.Count(new CountedApiDivergences(api, breaking, nonBreaking, accepted, At(day, time))
        {
            Operations = OperationDivergences.Of(
            [
                new OperationDivergence(new OperationKey(Keys[breakingOperation]), new DivergenceCounts(breaking, 0, 0)),
                new OperationDivergence(new OperationKey(Keys[nonBreakingOperation]), new DivergenceCounts(0, nonBreaking, accepted)),
            ]),
        });

    [Given("^une passe du catalogue le " + Day + " à " + Time + "$")]
    public async Task APassOfTheCatalogue(string day, string time)
    {
        clock.Now = At(day, time);
        var token = TestContext.Current.CancellationToken;
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);
        await projectExamples.HandleAsync(new ProjectApiExamplesCommand(PassId.New()), token);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), token);
        if (audit is { } summary && await sources.ReadAsync(token) is { } kept)
        {
            await sources.WriteAsync(kept.WithEach(entry => entry.AuditedAs(summary)), token);
        }
    }

    [When(@"^Karim ouvre la page d'(\S+)$")]
    [When(@"^Karim, de \S+, ouvre la page d'(\S+)$")]
    public async Task KarimOpensThePageOf(string name) =>
        page = await new ReadApiOperationUseCase(sources, sources, new CatalogueFreshness(threshold, clock), new Uri("https://microcks.acme.internal"), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiOperationQuery(new ApiName(name), null), TestContext.Current.CancellationToken);

    [Then(@"^l'en-tête de la page montre « (\S+) », le protocole « (\S+) », l'équipe « (\S+) » et la version « (\S+) »$")]
    public void TheHeaderShows(string name, string protocol, string owner, string version)
    {
        var read = Page();
        Assert.Equal((name, protocol, version), (read.Api.Name.Value, read.Protocol, read.Api.Version.Value));
        Assert.Equal([new TeamSpaceId(owner)], read.Owner.Teams);
    }

    [Then(@"^l'en-tête de la page montre le protocole « (\S+) »$")]
    public void TheHeaderShowsTheProtocol(string protocol) => Assert.Equal(protocol, Page().Protocol);

    [Then(@"^les exemples de la page sont groupés par opération :$")]
    public void TheExamplesAreGroupedByOperation(Table table) =>
        Assert.Equal(
            [.. table.Rows.Select(row => (row["opération"], Names(row["relus et livrés"]), Names(row["acceptés par la règle automatique"])))],
            [.. Page().Examples.Select(group => (group.Operation, Names(group.Examples.Reviewed), Names(group.Examples.Automatic)))]);

    [Then(@"^la page montre l'audit « (\d+) erreurs, (\d+) avertissements », audité le " + Day + " à " + Time + "$")]
    public void ThePageShowsTheAudit(int errors, int warnings, string day, string time)
    {
        var shown = Assert.IsType<CatalogueAuditViewModel>(Page().Audit);
        Assert.Equal((errors, warnings, At(day, time)), (shown.Errors, shown.Warnings, shown.AuditedAt));
    }

    [Then(@"^la page montre les écarts contrat / trafic vérifiés le " + Day + " à " + Time + ", par opération :$")]
    public void ThePageShowsTheDivergencesByOperation(string day, string time, Table table)
    {
        var divergences = Page().Divergences;
        Assert.Equal(At(day, time), divergences.Api.CheckedAt);
        Assert.Equal(
            [.. table.Rows.Select(row => (row["opération"], Number(row["cassants"]), Number(row["non cassants"]), Number(row["acceptés"])))],
            [.. divergences.Operations.Select(operation => (operation.Operation, operation.Breaking, operation.NonBreaking, operation.Accepted))]);
    }

    [Then(@"^la page ne montre ni la règle « (\S+) », ni un score, ni un verdict$")]
    public void ThePageShowsNeitherTheRuleNorAScore(string rule)
    {
        var written = JsonSerializer.Serialize(Page());
        Assert.DoesNotContain(rule, written, StringComparison.Ordinal);
        Assert.DoesNotContain("score", written, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("verdict", written, StringComparison.OrdinalIgnoreCase);
    }

    [Then(@"^le menu de la page liste les opérations Événements :$")]
    public void TheMenuListsTheEventsOperations(Table table) =>
        Assert.Equal([.. table.Rows.Select(row => row["opération"])], [.. Page().Operations.Select(operation => operation.Key)]);

    private ApiOperationViewModel Page() => Assert.IsType<ApiOperationViewModel>(page);

    private static int Number(string cell) => int.Parse(cell, CultureInfo.InvariantCulture);

    private static string Names(string cell) => string.Join(", ", cell.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static string Names(IEnumerable<OperationExampleViewModel> examples) => string.Join(", ", examples.Select(example => example.Example));

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private void Bind(string owner, string name) =>
        sources.Bind(new TeamBinding(new TeamSpaceId(owner), new RepositoryScope(Forge.GitHub, owner + "/" + name)));

    /// <summary>
    /// An example of the operation delivered by a merged pull request of its own, in the delivered examples journal of the
    /// team: reviewed by a person at <paramref name="reviewedAt"/>, or accepted by the team's rule (none).
    /// </summary>
    private void Deliver(string operation, string example, string reviewer, string? reviewedAt, string mergedAt)
    {
        pullRequests++;
        var number = (80 + pullRequests).ToString(CultureInfo.InvariantCulture);
        var address = $"https://github.com/acme/payments-api/pull/{number}";
        var opened = new JsonObject
        {
            ["line"] = "opened",
            ["api"] = api.Name.Value,
            ["version"] = api.Version.Value,
            ["operation"] = Keys[operation],
            ["example"] = example,
            ["technique"] = "nominal",
            ["origins"] = new JsonArray("dictionary"),
            ["reviewer"] = reviewer,
            ["openedAt"] = mergedAt,
            ["address"] = address,
            ["forge"] = "github",
            ["repository"] = "acme/payments-api",
            ["base"] = "main",
            ["head"] = $"foundry/proposal-{number}",
            ["number"] = number,
            ["commit"] = new string('0', 38) + (10 + pullRequests).ToString(CultureInfo.InvariantCulture),
        };
        if (reviewedAt is not null)
        {
            opened["reviewedAt"] = reviewedAt;
        }

        var settled = new JsonObject { ["line"] = "settled", ["address"] = address, ["state"] = "merged", ["settledAt"] = mergedAt };
        File.AppendAllLines(Path.Combine(shared.FullName, team, Journal), [opened.ToJsonString(), settled.ToJsonString()]);
    }
}
