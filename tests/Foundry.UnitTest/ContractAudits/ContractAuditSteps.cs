using Foundry.UnitTest.Authorization;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
// Bindings of contract-audit.feature: the scenarios enter through the use cases of Contract audits, wired to the shared
// listing of the team's contracts and to the team context's queries as a composition root wires them; every gateway is
// the in-memory InMemorySources.
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Reqnroll;
using Finding = Foundry.Domain.Contract.Finding;

namespace Foundry.UnitTest.ContractAudits;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ContractAuditSteps
{
    private const string OrderFile = "contracts/order-api.yaml";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId ClaimsTeam = new("claims-team");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");

    private static readonly Dictionary<string, RuleFamily> Families = new()
    {
        ["validité"] = RuleFamily.Validity,
        ["réponses d'erreur"] = RuleFamily.ErrorResponses,
        ["exemples"] = RuleFamily.Examples,
        ["nommage"] = RuleFamily.Naming,
    };

    private static readonly Dictionary<string, string> Settings = new()
    {
        ["erreur"] = "error",
        ["avertissement"] = "warning",
        ["désactivée"] = "disabled",
    };

    private static readonly Dictionary<string, RuleLevel> Levels = new()
    {
        ["erreur"] = RuleLevel.Error,
        ["avertissement"] = RuleLevel.Warning,
    };

    private readonly InMemorySources sources = new();
    private readonly AuditContractsUseCase auditContracts;
    private readonly ListContractAuditsUseCase listContractAudits;
    private readonly ListAuditRulesUseCase listAuditRules;
    private readonly RetrieveContractAuditUseCase retrieveContractAudit;
    private readonly Dictionary<TeamSpaceId, AuditOverviewViewModel> runs = [];
    private Exception? refusal;
    private AuditOverviewViewModel? lastRun;
    private Findings? firstFindings;
    private ContractAudited? exported;
    private IReadOnlyList<RepositoryName>? repositoriesReadBeforeClaims;

    private readonly UserRefusal refusedUser;
    private readonly AuditContractSourceReader auditSources;

    public ContractAuditSteps(UserRefusal refusedUser)
    {
        this.refusedUser = refusedUser;
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader());
        var declaredFiles = new TeamSpaceContracts(sources);
        var choices = new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources));
        var owned = new OwnedAuditSourceReader(
            sources,
            new OwnedApisOfDesign(ownership),
            new TeamDeclaredRepositories(declaredFiles),
            new TeamPrimarySources(new TeamSpacePrimarySources(new GitIsPrimary())));
        var teamContracts = new TeamContractSourcesReader(ownership, sources, new TeamDeclaredContractFiles(declaredFiles), sources,
                sources, sources);
        auditSources = new AuditContractSourceReader(owned, new DesignTeamContracts(new TeamContractsOfDesign(teamContracts)), sources, choices);
        auditContracts = new AuditContractsUseCase(auditSources, new StoppedClock(), sources, sources, SignedInUser.MemberOf(PaymentsTeam.Value, ClaimsTeam.Value));
        listContractAudits = new ListContractAuditsUseCase(owned, Contributor.OfTheTeam);
        listAuditRules = new ListAuditRulesUseCase(choices, Contributor.OfTheTeam);
        retrieveContractAudit = new RetrieveContractAuditUseCase(owned, Contributor.OfTheTeam);
    }

    [Given(@"Order API 1.3 importée dans Microcks, dont POST \/orders référence « #\/components\/schemas\/Adress », un schéma inexistant")]
    public void OrderApiWithAnUnresolvedReference()
    {
        ImportOrderApi();
    }

    [Given(@"Order API 1.3 importée dans Microcks, avec une erreur manquante, un exemple absent et un nommage incohérent")]
    public void OrderApiWithOneDefectPerFamily()
    {
        ImportOrderApi();
    }

    [Given(@"Payment API 2.1, sans défaut, importée dans Microcks")]
    public void PaymentApiWithoutDefect()
    {
        sources.ImportApi(ApiIdentity.Of("Payment API", "2.1"), "Payment API-2.1.yaml", AuditedContracts.PaymentApi, AuditedContracts.PaymentApiOutline());
    }

    [Given(@"Order API 1.3 dans le fichier « contracts\/order-api.yaml » du dépôt payments\/order-api de payments-team")]
    public void OrderApiInTheTeamRepository()
    {
        sources.SetUp(PaymentsTeam, SetupNaming(OrderRepository));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Commit(ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", OrderFile), AuditedContracts.OrderApi, AuditedContracts.OrderApiOutline());
    }

    [Given(@"claims-team, dont la première configuration nomme aussi le dépôt payments\/order-api, qui ne lui est pas lié")]
    public void ClaimsTeamNamesARepositoryItIsNotBoundTo()
    {
        sources.SetUp(ClaimsTeam, SetupNaming(OrderRepository));
        sources.Bind(ClaimsTeam, new RepositoryScope(Forge.GitHub, "claims/*"));
    }

    [Given(@"un contrat importé dans Microcks dont la lecture échoue")]
    public void AContractWhoseReadingFails()
    {
        sources.ImportBroken(ApiIdentity.Of("Broken API", "1.0"), "Broken API-1.0.yaml");
    }

    [When(@"l'administrateur ne lie plus le dépôt payments\/order-api à payments-team")]
    public void TheAdministratorUnbindsTheRepository()
    {
        sources.Unbind(PaymentsTeam);
    }

    [Given(@"Microcks qui ne répond plus")]
    [When(@"Microcks qui ne répond plus")]
    public void MicrocksStopped()
    {
        sources.StopMicrocks();
    }

    [When(@"^Karim, Lecteur de payments-team, lance l'audit de ses contrats$")]
    public async Task AReaderAudits() =>
        refusedUser.Refused = await Record.ExceptionAsync(() => new AuditContractsUseCase(auditSources, new StoppedClock(), sources, sources, SignedInUser.ReaderOf(PaymentsTeam.Value))
            .AuditAsync(PaymentsTeam, TestContext.Current.CancellationToken));

    [Then(@"^payments-team n'a aucun contrat audité$")]
    public async Task NothingIsAudited() => Assert.Null(await OrderApiInMicrocks());

    [When(@"Inès lance l'audit des contrats de payments-team")]
    [Given(@"Inès lance l'audit des contrats de payments-team")]
    public async Task InesAuditsHerTeamContracts()
    {
        lastRun = await auditContracts.AuditAsync(PaymentsTeam, TestContext.Current.CancellationToken);
        runs[PaymentsTeam] = lastRun;
        firstFindings = (await OrderApiInMicrocks())?.Audit.Report.Findings;
    }

    [When(@"Inès relance l'audit des contrats de payments-team")]
    public async Task InesAuditsAgain()
    {
        lastRun = await auditContracts.AuditAsync(PaymentsTeam, TestContext.Current.CancellationToken);
    }

    [When(@"Karim lance l'audit des contrats de claims-team")]
    public async Task KarimAuditsHisTeamContracts()
    {
        repositoriesReadBeforeClaims = sources.RepositoriesRead();
        lastRun = await auditContracts.AuditAsync(ClaimsTeam, TestContext.Current.CancellationToken);
        runs[ClaimsTeam] = lastRun;
    }

    [When(@"Inès exporte le rapport d'audit de « {}»")]
    public async Task InesExportsTheReportOf(string contract)
    {
        exported = await retrieveContractAudit.RetrieveAsync(PaymentsTeam, contract.Trim(), TestContext.Current.CancellationToken);
    }

    [Then(@"une erreur de la règle « audit.references v1 » de la famille validité nomme « #\/components\/schemas\/Adress » à l'opération « POST \/orders »")]
    public async Task AnErrorNamesTheReferenceAndTheOperation()
    {
        var finding = (await FindingsOf("microcks:Order API-1.3.yaml")).Values[0];
        Assert.Equal("audit.references v1", finding.Citation.Rule.Identity.Text());
        Assert.Equal(RuleFamily.Validity, finding.Citation.Rule.Family);
        Assert.Equal(RuleLevel.Error, finding.Level);
        Assert.Equal(["#/components/schemas/Adress"], finding.Observation.Arguments.Values);
        Assert.Equal(["POST /orders"], Sites(finding));
    }

    [Then(@"l'audit d'Order API 1.3 donne ces constats, dans cet ordre :")]
    public async Task TheAuditGivesTheseFindings(Reqnroll.DataTable table)
    {
        var expected = table.Rows
            .Select(row => new List<string> { Families[row["famille"]].Identifier, row["règle"], Levels[row["niveau"]].Identifier, row["nomme"], row["où"] })
            .ToList();
        var actual = (await FindingsOf("microcks:Order API-1.3.yaml")).Values
            .Select(finding => new List<string>
            {
                finding.Citation.Rule.Family.Identifier,
                finding.Citation.Rule.Identity.Text(),
                finding.Level.Identifier,
                string.Join(", ", finding.Observation.Arguments.Values),
                string.Join(", ", Sites(finding)),
            })
            .ToList();
        Assert.Equal(expected, actual);
    }

    [Then(@"la liste des contrats audités montre {word} API {word} de {word} avec {int} erreur(s) et {int} avertissement(s)")]
    public async Task TheListShows(string api, string version, string source, int errors, int warnings)
    {
        var listed = await listContractAudits.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken);
        var summary = listed.Contracts.First(contract => contract.ApiName == api + " API" && contract.ApiVersion == version && string.Equals(contract.Source, source, StringComparison.OrdinalIgnoreCase));
        Assert.Equal((errors, warnings, InMemorySources.Now), (summary.Errors, summary.Warnings, summary.AuditedAt));
    }

    [Then(@"la liste des contrats audités donne à chaque API ses constats par type :")]
    public async Task TheListCountsTheFindingsByType(Reqnroll.DataTable table)
    {
        var listed = await listContractAudits.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken);
        var actual = listed.Contracts.SelectMany(contract => contract.Types.Select(tally => $"{contract.ApiName} {contract.ApiVersion}, {tally.Type}, {tally.Errors}, {tally.Warnings}"));
        Assert.Equal(table.Rows.Select(row => $"{row["API"]}, {TypeNamed(row["type"])}, {row["erreurs"]}, {row["avertissements"]}").Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
    }

    [Then(@"la liste des contrats audités compte (\d+) constats de sécurité puis (\d+) de conception, toutes API confondues")]
    public async Task TheListCountsEveryFindingByType(int security, int design)
    {
        var types = (await listContractAudits.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Types;
        Assert.Equal([("security", security), ("design", design)], types.Select(tally => (tally.Type, (int)(tally.Errors + tally.Warnings))));
    }

    [Then(@"la liste des contrats audités ne donne aucun type à Payment API 2.1")]
    public async Task ACleanContractHasNoType() =>
        Assert.Empty(Assert.Single((await listContractAudits.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Contracts).Types);

    [Then(@"la liste des contrats audités donne à chaque source sa part :")]
    public async Task EachSourcePlaysItsPart(Reqnroll.DataTable table)
    {
        var roles = (await listContractAudits.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Contracts.ToDictionary(summary => summary.Key, summary => summary.Role);
        Assert.Equal(table.Rows.ToDictionary(row => row["contrat"], row => row["part"]), roles);
    }

    [Then(@"le rapport contient {int} constats, chacun dans l'artefact « contracts\/order-api.yaml » à ces lignes :")]
    public void TheReportKeepsEachLocation(int count, Reqnroll.DataTable table)
    {
        var findings = exported!.Audit.Report.Findings;
        Assert.Equal(count, findings.Values.Count);
        Assert.Equal(OrderFile, exported.Audit.Contract.Origin.Artifact);
        var expected = table.Rows.ToDictionary(row => row["règle"], row => row["lignes"]);
        var actual = findings.Values.ToDictionary(
            finding => finding.Citation.Rule.Identity.Text(),
            finding => string.Join(", ", finding.Observation.Locations.Values.Select(location => location.Line.Number)));
        Assert.Equal(expected, actual);
    }

    [Then(@"le rapport de Payment API 2.1 ne contient aucun constat")]
    public async Task TheReportOfACleanContractIsEmpty()
    {
        Assert.Empty((await FindingsOf("microcks:Payment API-2.1.yaml")).Values);
    }

    [Then(@"claims-team n'a aucun contrat audité et son audit n'a jamais lu le dépôt payments\/order-api")]
    public void ClaimsTeamAuditedNothingAndNeverReadTheRepository()
    {
        Assert.Empty(lastRun!.Contracts);
        Assert.Equal(repositoriesReadBeforeClaims, sources.RepositoriesRead());
    }

    [Then(@"l'audit de « git:contracts\/order-api.yaml » est introuvable pour claims-team")]
    public async Task TheAuditOfAnotherTeamIsNotFound()
    {
        var refusal = await Assert.ThrowsAsync<ContractAuditNotFoundException>(async () => await retrieveContractAudit.RetrieveAsync(ClaimsTeam, "git:" + OrderFile, TestContext.Current.CancellationToken));
        Assert.Equal("git:" + OrderFile, refusal.Contract);
    }

    [Then(@"l'audit de « {}» est introuvable pour payments-team")]
    public async Task TheAuditIsNotFoundForPaymentsTeam(string contract)
    {
        await Assert.ThrowsAsync<ContractAuditNotFoundException>(async () => await retrieveContractAudit.RetrieveAsync(PaymentsTeam, contract.Trim(), TestContext.Current.CancellationToken));
    }

    [Then(@"la liste des contrats audités de payments-team compte {int} contrat(s)")]
    public async Task TheListCounts(int count)
    {
        Assert.Equal(count, (await listContractAudits.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Contracts.Count);
    }

    [Then(@"l'audit signale Microcks injoignable")]
    public void TheAuditReportsMicrocksUnreached()
    {
        Assert.Equal(["microcks"], lastRun!.Unreached);
    }

    [Then(@"l'audit d'Order API 1.3 donne les mêmes constats qu'au premier passage")]
    public async Task TheSameContractGivesTheSameFindings()
    {
        Assert.Equal(4, firstFindings!.Values.Count);
        Assert.Equal(firstFindings, await FindingsOf("microcks:Order API-1.3.yaml"));
    }

    [Then(@"l'audit signale « {}» écarté de l'audit")]
    public void TheAuditListsTheContractLeftOut(string contract)
    {
        Assert.Equal([contract.Trim()], lastRun!.Unreadable);
        Assert.Contains(sources.Left, left => left.StartsWith(contract.Trim() + ": ", StringComparison.Ordinal));
    }

    [Given(@"le même contrat dans le fichier « contracts\/order-api.yaml » du dépôt claims\/order-api de claims-team")]
    public void TheSameContractInTheClaimsRepository()
    {
        var claims = new RepositoryName(Forge.GitHub, "claims/order-api");
        sources.SetUp(ClaimsTeam, SetupNaming(claims));
        sources.Bind(ClaimsTeam, new RepositoryScope(Forge.GitHub, "claims/*"));
        sources.Commit(ContractLocation.Of(Forge.GitHub, claims.Value, "main", OrderFile), AuditedContracts.OrderApi, AuditedContracts.OrderApiOutline());
    }

    [Given(@"^([a-z-]+) règle « ([a-z.-]+) » en (erreur|avertissement|désactivée) dans .foundry/rules/audit.yaml, version (\d+)$")]
    [When(@"^([a-z-]+) règle « ([a-z.-]+) » en (erreur|avertissement|désactivée) dans .foundry/rules/audit.yaml, version (\d+)$")]
    public void TheTeamSetsARule(string teamSpace, string rule, string level, int version)
    {
        sources.SetRule(new TeamSpaceId(teamSpace), rule, Settings[level], version);
    }

    [Given(@"^([a-z-]+) active le jeu « ([a-z]+) » dans .foundry/rules/audit.yaml, version (\d+)$")]
    public void TheTeamEnablesASet(string teamSpace, string set, int version)
    {
        sources.EnableSet(new TeamSpaceId(teamSpace), set, version);
    }

    [Given(@"Claims API 0.9 importée dans Microcks, dont l'opération GET \/claims\/\{claimId} ne déclare aucun schéma de sécurité")]
    public void ClaimsApiWithAnUnsecuredOperation()
    {
        sources.ImportApi(ApiIdentity.Of("Claims API", "0.9"), "Claims API-0.9.yaml", AuditedContracts.ClaimsApi, AuditedContracts.ClaimsApiOutline());
    }

    [Given(@"Refunds API 1.0 importée dans Microcks, dont POST \/refunds reçoit « #\/components\/schemas\/Refund » et répond « #\/components\/schemas\/Receipt »")]
    public void RefundsApiWhoseBodyIsReferenced()
    {
        var content = Resources.Read("reference/refunds-api-1.0-security/refunds-api.yaml");
        Import(content, new YamlContractOutlines().Outline(content));
    }

    [Then(@"l'audit de Refunds API 1.0 donne ces constats de sécurité :")]
    public async Task TheAuditGivesTheseSecurityFindings(Reqnroll.DataTable table)
    {
        var actual = (await FindingsOf("microcks:Refunds API-1.0.yaml")).Values
            .Where(finding => finding.Citation.Rule.Family == RuleFamily.Security)
            .Select(finding => new List<string> { finding.Citation.Rule.Identity.Text(), string.Join(", ", finding.Observation.Arguments.Values), string.Join(", ", Sites(finding)) });
        Assert.Equal(table.Rows.Select(row => new List<string> { row["règle"], row["cite"], row["où"] }), actual);
    }

    [When(@"Inès tente l'audit des contrats de payments-team")]
    public async Task InesTriesToAudit()
    {
        refusal = await Assert.ThrowsAnyAsync<Exception>(async () => await auditContracts.AuditAsync(PaymentsTeam, TestContext.Current.CancellationToken));
    }

    [Then(@"^([a-z-]+) voit la règle « ([a-z.-]+ v\d+) » en (erreur|avertissement), avec le jeu de règles « ([a-z0-9 -]+) »$")]
    public async Task TheTeamSeesTheRuleAtItsLevel(string teamSpace, string rule, string level, string ruleset)
    {
        var team = new TeamSpaceId(teamSpace);
        Assert.Equal(ruleset, runs[team].Ruleset);
        var levelsSeen = (await retrieveContractAudit.RetrieveAsync(team, "git:" + OrderFile, TestContext.Current.CancellationToken)).Audit.Report.Findings.Values
            .Where(finding => finding.Citation.Rule.Identity.Text() == rule)
            .Select(finding => finding.Level.Identifier)
            .Distinct()
            .ToList();
        Assert.Equal([Levels[level].Identifier], levelsSeen);
    }

    [Then(@"une erreur de la règle « security.authentication v2 » cite « API2:2023 » à l'opération « GET \/claims\/\{claimId} »")]
    public async Task ASecurityFindingCitesItsCategory()
    {
        var authentication = (await FindingsOf("microcks:Claims API-0.9.yaml")).Values
            .Where(finding => finding.Citation.Rule.Identity.Text() == "security.authentication v2")
            .ToList();
        var finding = Assert.Single(authentication);
        Assert.Equal(RuleFamily.Security, finding.Citation.Rule.Family);
        Assert.Equal(RuleLevel.Error, finding.Level);
        Assert.Equal("API2:2023", finding.Observation.Arguments.Values[0]);
        Assert.Equal(["GET /claims/{claimId}"], Sites(finding));
    }

    [Then(@"le jeu de règles de payments-team couvre les 10 catégories de l'OWASP API Top 10, de API1:2023 à API10:2023")]
    public async Task TheSecuritySetCoversTheTenCategories()
    {
        var security = (await listAuditRules.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Rules.Where(rule => rule.Family == "security").Select(rule => rule.Category);
        Assert.Equal(Enumerable.Range(1, 10).Select(number => "API" + number + ":2023"), security);
    }

    [Then(@"l'audit d'Order API 1.3 ne donne aucun constat de la règle « {}»")]
    public async Task NoFindingOfTheDisabledRule(string rule)
    {
        Assert.DoesNotContain((await FindingsOf("microcks:Order API-1.3.yaml")).Values, finding => finding.Citation.Rule.Identity.Id == rule.Trim());
    }

    [Then(@"l'audit indique {int} règle(s) désactivée(s)")]
    public async Task TheAuditCountsTheDisabledRules(int count)
    {
        Assert.Equal(count, lastRun!.DisabledRules.Count);
        Assert.Equal(count, (await listContractAudits.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).DisabledRules.Count);
    }

    [Then(@"la liste des contrats audités de payments-team nomme le jeu de règles « {}» avec {int} règle(s) désactivée(s)")]
    public async Task TheListNamesTheRulesetOfItsAudits(string ruleset, int disabled)
    {
        var listed = await listContractAudits.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken);
        Assert.Equal(ruleset.Trim(), listed.Ruleset);
        Assert.Equal(disabled, listed.DisabledRules.Count);
        Assert.Equal([ruleset.Trim()], listed.Contracts.Select(summary => summary.Ruleset).Distinct());
    }

    [Then(@"l'audit est refusé en nommant « {}»")]
    public void TheAuditIsRefusedNaming(string entry)
    {
        var invalid = Assert.IsType<AuditRulesInvalidException>(refusal);
        Assert.Equal(entry.Trim(), invalid.Entry);
    }

    [Given(@"Customer Accounts 1.0 importée dans Microcks, dont GET \/customers\/by-siren\/\{siren} ne déclare que 200 et 400")]
    public void CustomerAccountsWithoutNotFound() => Import(AuditedContracts.CustomerAccounts, AuditedContracts.CustomerAccountsOutline());

    [Given(@"API Pastry 2.0 importée dans Microcks, dont PATCH \/pastry\/\{name} reçoit un corps à champs requis et déclare 200 et 404, sans réponse 400")]
    public void PastryWithoutBadRequest() => Import(AuditedContracts.Pastry, AuditedContracts.PastryOutline());

    [Given(@"Claims and Contracts 1.0 importée dans Microcks, dont GET \/claims est couverte par un schéma de sécurité OAuth2 à scopes et ne déclare ni 401 ni 403")]
    public void ClaimsUnderScopedOAuth2() => Import(AuditedContracts.ScopedClaims, AuditedContracts.SecuredClaimsOutline(scoped: true));

    [Given(@"Claims and Contracts 1.0 importée dans Microcks, dont GET \/claims est couverte par un schéma de sécurité sans scope et ne déclare ni 401 ni 403")]
    public void ClaimsUnderATokenWithoutScope() => Import(AuditedContracts.UnscopedClaims, AuditedContracts.SecuredClaimsOutline(scoped: false));

    [Given(@"Claims and Contracts 1.0 importée dans Microcks, dont GET \/customers\/\{customerId}\/open-items déclare déjà 404 et GET \/status n'a ni paramètre de chemin, ni corps, ni sécurité")]
    public void ClaimsDeclaringTheirExpectedErrors() => Import(AuditedContracts.DeclaredClaims, AuditedContracts.DeclaredClaimsOutline());

    [Then(@"l'audit de claims-team donne ces constats d'erreur attendue :")]
    public async Task TheAuditGivesTheseExpectedErrors(Reqnroll.DataTable table)
    {
        var expected = table.Rows
            .Select(row => new List<string> { Families[row["famille"]].Identifier, row["règle"], Levels[row["niveau"]].Identifier, Expected(row["cite"]), row["où"] })
            .ToList();
        var actual = (await ExpectedErrorFindings(ClaimsTeam))
            .Select(finding => new List<string>
            {
                finding.Citation.Rule.Family.Identifier,
                finding.Citation.Rule.Identity.Text(),
                finding.Level.Identifier,
                string.Join(", ", finding.Observation.Arguments.Values),
                string.Join(", ", Sites(finding)),
            })
            .ToList();
        Assert.Equal(expected, actual);
    }

    [Then(@"l'audit de claims-team ne donne aucun constat d'erreur attendue, ni à « {}» ni à « {}»")]
    public async Task TheAuditGivesNoExpectedErrorAt(string first, string second)
    {
        Assert.Single((await listContractAudits.ListAsync(ClaimsTeam, TestContext.Current.CancellationToken)).Contracts);
        var sites = (await ExpectedErrorFindings(ClaimsTeam)).SelectMany(Sites).ToList();
        Assert.DoesNotContain(first.Trim(), sites);
        Assert.DoesNotContain(second.Trim(), sites);
    }

    [Then(@"la liste des contrats audités de claims-team nomme le jeu de règles « {}»")]
    public async Task TheClaimsListNamesItsRuleset(string ruleset)
    {
        Assert.Equal(ruleset.Trim(), (await listContractAudits.ListAsync(ClaimsTeam, TestContext.Current.CancellationToken)).Ruleset);
    }

    private void Import(string content, ContractOutline outline) =>
        sources.ImportApi(outline.Api, outline.Api.Name.Value + "-" + outline.Api.Version.Value + ".yaml", content, outline);

    /// <summary>The findings of <c>audit.expected-errors</c> of every contract the team space audited.</summary>
    private async Task<List<Finding>> ExpectedErrorFindings(TeamSpaceId team)
    {
        var findings = new List<Finding>();
        foreach (var contract in (await listContractAudits.ListAsync(team, TestContext.Current.CancellationToken)).Contracts)
        {
            findings.AddRange((await retrieveContractAudit.RetrieveAsync(team, contract.Key, TestContext.Current.CancellationToken)).Audit.Report.Findings.Values);
        }
        return [.. findings.Where(finding => finding.Citation.Rule.Identity.Id == "audit.expected-errors")];
    }

    /// <summary>« 404 attendue »: the status the finding names.</summary>
    private static string Expected(string cited) => cited[..cited.IndexOf(' ', StringComparison.Ordinal)];

    private void ImportOrderApi() =>
        sources.ImportApi(ApiIdentity.Of("Order API", "1.3"), "Order API-1.3.yaml", AuditedContracts.OrderApi, AuditedContracts.OrderApiOutline());

    private async Task<ContractAudited?> OrderApiInMicrocks() =>
        (await listContractAudits.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Contracts.Any(contract => contract.Key == "microcks:Order API-1.3.yaml")
            ? await retrieveContractAudit.RetrieveAsync(PaymentsTeam, "microcks:Order API-1.3.yaml", TestContext.Current.CancellationToken)
            : null;

    private async Task<Findings> FindingsOf(string contract) => (await retrieveContractAudit.RetrieveAsync(PaymentsTeam, contract, TestContext.Current.CancellationToken)).Audit.Report.Findings;

    private static List<string> Sites(Finding finding) => [.. finding.Observation.Locations.Values.Select(location => location.Site.Name)];

    private static TeamSetup SetupNaming(RepositoryName repository) =>
        new(new ContractSource(repository, new ContractFilePattern("contracts/*.yaml")), new DeliveryPlan(DeliveryChannel.Zip, null));

    /// <summary>Every team holds its repository as the primary source.</summary>
    private sealed class GitIsPrimary : ITeamContractSourcesGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(PrimarySource(teamSpaceId));

        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) => Foundry.Domain.SharedKernel.PrimarySource.Git;
    }

    private static string TypeNamed(string written) => written switch
    {
        "sécurité" => "security",
        "conception" => "design",
        _ => throw new ArgumentOutOfRangeException(nameof(written), written, null),
    };
}
