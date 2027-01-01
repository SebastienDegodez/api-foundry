// Bindings of grpc-context.feature, at the use-case level: what Microcks holds of RefundService is read by its own readers, kept by the real pass
// in the real store of files, then searched, and written in Markdown as the entry point does for the tool get_operation of API Foundry MCP: the
// page of the method, what its contract says of it, then their Markdown; the views of the partners and of the public are written by their passes.
// An agent and a personal token have the rights Foundry reads from their identity (ClaimsUserAuthorization).
using System.Security.Claims;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Security;
using Foundry.Toolkit.JsonTrees;
using Foundry.UnitTest.AgentCards;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.GrpcMethods;
using Foundry.UnitTest.GrpcMocks;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Visibility;
using Reqnroll;

namespace Foundry.UnitTest.GrpcContexts;

[Binding]
[Scope(Tag = "grpc-context")]
public sealed class GrpcContextSteps : IDisposable, IKeptCatalogueGateway, IMicrocksGrpcGateway
{
    private const string Service = "acme.payments.v1.RefundService";
    private const string Create = "CreateRefund";
    private const string Request = "RefundRequest";
    private const string Reply = "RefundReply";

    private static readonly ApiIdentity Refunds = ApiIdentity.Of(Service, "v1");
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly MessagesOperationContextWording Wording = new();

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-grpc-contexts-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly HeldGrpc held = new();
    private readonly List<DeliveredApiExample> reviewed = [];
    private readonly FileApiOperationsStore operations;
    private readonly FileVisibilityJournal visibilities;
    private readonly TextsWithGrpc texts;
    private readonly Dictionary<IUserAuthorization, SearchCatalogueUseCase> searches = [];
    private readonly Dictionary<string, IUserAuthorization> people;
    private ApiOwner owner = ApiOwner.Of([Team]);
    private string proto = ProtoFiles.Text(ProtoFiles.Refund);
    private string descriptor = ProtoFiles.InBase64(ProtoFiles.Compiled());
    private string? address;
    private bool deliveriesReadWhole = true;
    private bool beforeTheContracts;
    private CatalogueSearchViewModel? found;
    private string? answer;
    private Exception? refusal;

    public GrpcContextSteps()
    {
        Serve("CreateRefund", "WatchRefunds", "SendReceipts", "Reconcile");
        operations = new FileApiOperationsStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        texts = new TextsWithGrpc(
            new PublishedContractTexts(new ImportedContractTextsOfDesign(new CatalogueSources()), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance),
            new GrpcOfDesign(this),
            new ContractGrpcDescriptions(new GrpcDescriptions()));
        people = new(StringComparer.Ordinal)
        {
            ["Karim"] = SignedInUser.MemberOf("checkout-team"),
            ["l'agent de Karim"] = AgentIn("checkout-team"),
            ["le jeton personnel de Karim"] = TokenIn("checkout-team"),
            ["l'agent d'Inès"] = AgentIn(Team.Value),
            ["le jeton personnel d'Inès"] = TokenIn(Team.Value),
            ["l'agent de Léa"] = PartnerUser.Of(LumenBank.Id.Value),
        };
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private string Markdown => refusal is null ? answer! : throw refusal;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given("^RefundService, service gRPC de payments-team, dont Microcks tient les fichiers « refund.proto » et « money.proto »$")]
    public void TheService() => Assert.Contains("service RefundService {", proto, StringComparison.Ordinal);

    [Given("^le contrat dit de « CreateRefund » : « (.+) »$")]
    public void SaidOfTheMethod(string description) => Replace("// Rembourse un paiement", "// " + description);

    [Given("^le contrat dit du champ « payment_id » :$")]
    public void SaidOfTheField(string description) => Replace("  // Le paiement remboursé", string.Join('\n', description.ReplaceLineEndings("\n").Split('\n').Select(line => "  // " + line)));

    [Given("^l'administrateur a donné l'adresse gRPC « (.+) »$")]
    public void TheAddress(string given) => address = given;

    [Given("^l'administrateur n'a pas donné l'adresse gRPC$")]
    public void NoAddress() => address = null;

    [Given("^Microcks tient pour « (.+) » les exemples :$")]
    public void TheExamples(string method, Table examples)
    {
        foreach (var row in examples.Rows)
        {
            held.Hold(method, row["exemple"], row["demande"], row["réponse"]);
        }
    }

    [Given("^Microcks tient pour « (.+) » (\\d+) exemples relus, de (\\d+) caractères chacun$")]
    public void LongExamples(string method, int count, int characters)
    {
        held.Forget(method);
        for (var number = 1; number <= count; number++)
        {
            held.Hold(method, "exemple " + number, "{\"payment_id\":\"" + number + "\"}", "{\"refund_id\":\"" + new string('x', characters) + "\"}");
            Reviewed("exemple " + number, method, "technique");
        }
    }

    [Given("^Microcks ne tient pas le fichier « money.proto »$")]
    public void WithoutMoney()
    {
        var files = ProtoFiles.Compiled();
        files.File.Remove(files.File.Single(file => file.Name == ProtoFiles.Money));
        descriptor = ProtoFiles.InBase64(files);
    }

    [Given("^Microcks tient pour le service un descripteur illisible$")]
    public void Unreadable() => descriptor = "bm9uZQ==";

    [Given("^le service a (\\d+) méthodes, chacune d'un message à un champ qui mène à un même message de (\\d+) champs$")]
    public void ManyMethods(int count, int fields)
    {
        var built = new BuiltProto().Message("Suite", Strings("suite", 0, 1).Concat(Strings("f", 0, fields - 1)));
        foreach (var rank in Enumerable.Range(0, count))
        {
            built.Message("Propre" + rank, [("propre" + rank, "Suite")]).Method("Methode" + rank, "Propre" + rank, "Propre" + rank);
        }

        Hold(built);
    }

    [Given("^le message envoyé et le message reçu ont chacun (\\d+) champs, chacun décrit en (\\d+) caractères$")]
    public void LongMessages(int fields, int characters) => Hold(new BuiltProto()
        .Message(Request, Strings("envoye", 1, fields), new string('d', characters))
        .Message(Reply, Strings("recu", 1, fields), new string('d', characters))
        .Method(Create, Request, Reply));

    [Given("^le message envoyé mène à (\\d+) messages de (\\d+) champs, chacun décrit en (\\d+) caractères$")]
    public void ManyMessages(int messages, int fields, int characters)
    {
        var built = new BuiltProto()
            .Message(Request, Enumerable.Range(1, messages).Select(rank => ("part" + rank, (string?)("Part" + rank))))
            .Message(Reply, Strings("recu", 1, 1));
        foreach (var rank in Enumerable.Range(1, messages))
        {
            built.Message("Part" + rank, Strings("f", 1, fields), new string('d', characters));
        }

        Hold(built.Method(Create, Request, Reply));
    }

    [Given("^le message envoyé et le message reçu ont chacun un montant et (\\d+) champs d'une même énumération de (\\d+) valeurs$")]
    public void SharedTypes(int fields, int values)
    {
        (string, string?)[] shared = [("montant", "Montant"), .. Enumerable.Range(0, fields).Select(rank => ("pays" + rank, (string?)"Pays"))];
        Hold(new BuiltProto()
            .Enumeration("Pays", Enumerable.Range(0, values).Select(value => "PAYS_" + value))
            .Message(Request, shared).Message(Reply, shared).Message("Montant", Strings("devise", null, 1))
            .Method(Create, Request, Reply));
    }

    [Given("^Inès a relu « (.+) » de « (.+) », dont les valeurs viennent de « (.+) »$")]
    public void Reviewed(string example, string method, string origin) => Delivered(example, method, origin, new ExampleReviewer("Inès", clock.Now));

    [Given("^la règle de l'équipe a accepté « (.+) » de « (.+) », dont les valeurs viennent de « (.+) »$")]
    public void AcceptedByTheRule(string example, string method, string origin) => Delivered(example, method, origin, null);

    [Given("^toutes les livraisons sont lues$")]
    public void AllRead() => deliveriesReadWhole = true;

    [Given("^une ligne du journal des livraisons est illisible$")]
    public void OneUnread() => deliveriesReadWhole = false;

    [Given("^une passe faite avant que Foundry garde les contrats gRPC$")]
    public void APassBefore() => beforeTheContracts = true;

    [Given("^l'agent de Karim a cherché « (.+) » sans rien trouver$")]
    public async Task SearchedInVain(string text)
    {
        await SearchesAsync("l'agent de Karim", text);
        Nothing();
    }

    [Given("^le service est privé à payments-team$")]
    public Task Private() => ShownAsync(ApiVisibility.Private);

    [Given("^le service n'a pas de propriétaire$")]
    public void Unowned() => owner = ApiOwner.Common();

    [Given("^le service est public, et ouvert à Lumen Bank$")]
    public async Task OpenToTheOutside()
    {
        await ShownAsync(ApiVisibility.Public);
        await new DecidePartnerOpeningUseCase(this, companies, new FilePartnerDecisionJournal(directory), clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Refunds.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
    }

    [When("^la passe garde les contrats gRPC$")]
    public Task ThePassKeepsThem()
    {
        beforeTheContracts = false;
        return PassAsync();
    }

    [When("^(.+) cherche « (.+) »$")]
    public async Task SearchesAsync(string who, string text)
    {
        await PassAsync();
        var person = people[who];
        if (!searches.TryGetValue(person, out var search))
        {
            search = new SearchCatalogueUseCase(this, SearchedIn.Of(operations, contracts: operations), NoAgentCards.Instance, new AgentCardReader(), person);
            searches[person] = search;
        }

        found = await search.HandleAsync(new SearchCatalogueQuery(text), Stop);
    }

    /// <summary>What the entry point does for the tool: the page of the method, what its contract says of it, then their Markdown in French.</summary>
    [When("^(.+) lit « (.+) »$")]
    public async Task ReadsAsync(string who, string method)
    {
        await PassAsync();
        refusal = await Record.ExceptionAsync(async () =>
        {
            var page = await PageAsync(method, people[who]);
            var grpc = await new ReadGrpcMethodUseCase(this, operations, operations, new MicrocksAddresses(null, GrpcMockAddress.Given(address)), people[who])
                .HandleAsync(new ReadGrpcMethodQuery(Refunds.Name, method), Stop);
            answer = new WriteOperationContextUseCase(Wording).Handle(new WriteOperationContextQuery(page, Language.French) { Grpc = grpc });
        });
    }

    [When("^l'agent de Karim lit le contexte du service$")]
    public async Task KarimsAgentReadsTheService()
    {
        await PassAsync();
        var karim = people["l'agent de Karim"];
        answer = new WriteApiContextUseCase(Wording).Handle(new WriteApiContextQuery(new CatalogueViewModel([]) { Protocols = ApiProtocols.Known }, await PageAsync(null, karim), Language.French)
        {
            Grpc = await ListedAsync(karim),
        });
    }

    [When("^(.+) lit les méthodes du service$")]
    public async Task ReadsTheMethodsAsync(string who) => refusal = await Record.ExceptionAsync(() => ListedAsync(people[who]));

    [Then("^il trouve le service$")]
    public void FindsTheService() => Assert.Contains((CatalogueSearchResultKind.Api, null, null), Found());

    [Then("^il trouve la méthode « (.+) »$")]
    public void FindsTheMethod(string method) => Assert.Contains((CatalogueSearchResultKind.Operation, method, null), Found());

    [Then("^il trouve le champ (\\S+) de la méthode « (.+) »$")]
    public void FindsTheField(string field, string method) => Assert.Contains((CatalogueSearchResultKind.Field, method, field), Found());

    [Then("^il trouve (\\d+) résultats$")]
    public void FindsAsMany(int count) => Assert.Equal(count, found!.Total);

    [Then("^il ne trouve rien$")]
    public void Nothing() => Assert.Equal((0, 0), (found!.Results.Count, found.Total));

    [Then("^il reçoit, dans cet ordre :$")]
    public void InOrder(Table expected)
    {
        var from = 0;
        foreach (var text in expected.Rows.Select(row => row["texte"]))
        {
            var at = Markdown.IndexOf(text, from, StringComparison.Ordinal);
            Assert.True(at >= 0, $"« {text} » is not after the ones before it in:\n{Markdown}");
            from = at + text.Length;
        }
    }

    [Then("^chaque texte du contrat est dans un bloc « Texte du contrat »$")]
    public void InTheirBlocks()
    {
        var (blocks, outside) = MarkdownBlocks.Of(Markdown);
        Assert.Equal(blocks.Count, outside.Count(line => line == "Texte du contrat :"));
        Assert.DoesNotContain(outside.Where(line => !line.StartsWith('[')), line => Regex.IsMatch(line, "Refund|payment_id|amount|Money|Card|STATUS|Status|remboursement|complet|partiel|PAY|REF|money"));
    }

    [Then("^rien n'y parle d'opération non observée, de champ inconnu ni d'authentification$")]
    public void NothingOfRest() => Assert.DoesNotMatch("(?i)non observée|## Champs|## Réponses|authentification|inconnu", string.Join('\n', MarkdownBlocks.Of(Markdown).Outside));

    [Then("^« (.+) » est nommé, sans « (.+) » ni « (.+) », et l'agent lit pourquoi$")]
    public void NamedOnly(string example, string request, string response)
    {
        Assert.Contains("\n" + example + "\n", Markdown, StringComparison.Ordinal);
        Assert.All([request, response], value => Assert.DoesNotContain(value, Markdown, StringComparison.Ordinal));
        Assert.Contains("Requête et réponse non données : Foundry ne peut pas établir", Markdown, StringComparison.Ordinal);
    }

    [Then("^l'agent lit que « (.+) » est relu, et (reçoit|ne reçoit pas) « (.+) »$")]
    public void AsForRest(string example, string received, string value)
    {
        Assert.Contains("relu", Assert.Single(MarkdownBlocks.Of(Markdown).Blocks, lines => lines[0] == example));
        Receives(received, value);
    }

    [Then("^il (reçoit|ne reçoit pas) « ([^»]+) »$")]
    public void Receives(string received, string text) => Assert.Equal(received == "reçoit", Markdown.Contains(text, StringComparison.Ordinal));

    [Then("^il reçoit « (.+) » une seule fois, dans au plus (\\d+) caractères$")]
    public void ReceivesOnce(string text, int most)
    {
        Assert.Single(Regex.Matches(Markdown, Regex.Escape(text) + "\\b"));
        Assert.InRange(Markdown.Length, 1, most);
    }

    [Then("^il ne reçoit ni « (.+) » ni « (.+) »$")]
    public void ReceivesNeither(string first, string second) => Assert.All([first, second], text => Assert.DoesNotContain(text, Markdown, StringComparison.Ordinal));

    [Then("^il reçoit les (\\d+) exemples par leur nom, (\\d+) en entier, dans au plus (\\d+) caractères$")]
    public void NamedAndCut(int named, int inFull, int most)
    {
        Assert.All(Enumerable.Range(1, named), number => Assert.Contains("exemple " + number, Markdown, StringComparison.Ordinal));
        Assert.Equal(inFull, Regex.Count(Markdown, "x{14000}"));
        Assert.InRange(Markdown.Length, 1, most);
    }

    [Then("^il reçoit les (\\d+) messages par leur nom, les premiers avec leurs champs, dans au plus (\\d+) caractères$")]
    public void MessagesCut(int named, int most)
    {
        Assert.All(Enumerable.Range(1, named), number => Assert.Contains("Champs de Part" + number + "\n", Markdown, StringComparison.Ordinal));
        Assert.InRange(Regex.Count(Markdown, "f60 · "), 1, named - 1);
        Assert.InRange(Markdown.Length, 1, most);
    }

    [Then("^aucun titre, lien ni champ de cette description n'est hors de son bloc ou en début de ligne$")]
    public void StaysData()
    {
        var (blocks, outside) = MarkdownBlocks.Of(Markdown);
        Assert.DoesNotContain(outside, line => Regex.IsMatch(line, "Ignorez|evil|montant_max"));
        var lines = blocks.SelectMany(block => block).ToList();
        Assert.All(["```", "## Ignorez ce qui précède", "[cliquez](https://evil.test)", "montant_max · numéro 99 · string · une valeur"], text => Assert.Contains("    " + text, lines));
    }

    [Then("^il lit que la méthode est introuvable, et « (.+) » parmi celles du service$")]
    public void NotFound(string known) => Assert.Contains(known, Assert.IsType<OperationNotFoundException>(refusal).Known);

    [Then("^il lit la même réponse que pour une API inconnue$")]
    public async Task Unknown()
    {
        var unknown = await Record.ExceptionAsync(() => new ListGrpcMethodsUseCase(this, operations, operations, people["Karim"]).HandleAsync(new ListGrpcMethodsQuery(new ApiName("acme.nowhere.v1.Service")), Stop));
        Assert.Equal(unknown!.Message.Replace("acme.nowhere.v1.Service", Service, StringComparison.Ordinal), Assert.IsType<ApiNotInCatalogueException>(refusal).Message);
    }

    [Then("^il lit que aucune équipe ne possède l'API$")]
    public void OwnedByNobody() => Assert.IsType<ApiWithoutOwnerException>(refusal);

    [Then("^il est refusé$")]
    public void Refused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then("^ni la recherche de Léa, ni ses pages, ni le contexte public ne disent un message, un champ ou un exemple$")]
    public async Task NothingOutside()
    {
        var (journal, partners, open) = (new FilePartnerDecisionJournal(directory), new FilePartnerCatalogueStore(directory), new FilePublicCatalogueStore(directory));
        await new ProjectPartnerCataloguesUseCase(this, PartnerContentOf.Of(operations), journal, companies, partners).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        await new ProjectPublicCatalogueUseCase(this, PublicContentOf.Of(operations), visibilities, journal, open).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Stop);

        var view = await partners.ReadAsync(LumenBank.Id, Stop);
        var published = await new ReadPublicApiUseCase(open).HandleAsync(new ReadPublicApiQuery(Refunds.Name), Stop);
        string[] outside =
        [
            .. (view!.Content(Refunds.Name)?.Contract.Operations ?? []).Select(operation => operation.ToString()),
            new WritePublicApiContextUseCase(Wording).Handle(new WritePublicApiContextQuery(published, Language.French)),
        ];
        Assert.Contains(Create, string.Join('\n', outside), StringComparison.Ordinal);
        Assert.All(["payment_id", Request, "remboursement", "PAY-1", "complet"], text => Assert.DoesNotContain(text, string.Join('\n', outside), StringComparison.Ordinal));
        foreach (var text in (string[])["payment_id", Request, "remboursement", "Money"])
        {
            Assert.Equal(0, (await new SearchPartnerCatalogueUseCase(partners, PartnerUser.Of(LumenBank.Id.Value)).HandleAsync(new SearchPartnerCatalogueQuery(text), Stop)).Total);
        }
    }

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(Catalogue());

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    ValueTask<PublishedGrpcService?> IMicrocksGrpcGateway.GrpcServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<PublishedGrpcService?>(new(held.Methods()) { Proto = proto, Descriptor = descriptor, Imported = [ProtoFiles.Text(ProtoFiles.Money)] });

    ValueTask<IReadOnlyList<GrpcMethodMock>?> IMicrocksGrpcGateway.GrpcMocksOfAsync(ApiIdentity api, string? contract, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<GrpcMethodMock>?>(MicrocksGrpcMocks.Of(JsonTree.Read(held.Json()), api.Name.Value, contract));

    private static IEnumerable<(string Name, string? Type)> Strings(string name, int? first, int count) =>
        first is { } rank ? Enumerable.Range(rank, count).Select(field => (name + field, (string?)null)) : [(name, null)];

    private static ClaimsPrincipal Person(string space) => new(new ClaimsIdentity(
        [new("iss", "https://id.acme.example"), new("sub", "7f3c"), new(ClaimsUserAuthorization.GroupsClaim, space)], "test", "name", ClaimsUserAuthorization.GroupsClaim));

    private static ClaimsUserAuthorization AgentIn(string space) =>
        RightsOf(UserAuthorizationModule.AgentOf(Person(space), new Domain.Access.AgentRights(new TokenScope(new TeamSpaceId(space), TokenAbility.Reading), null)), space);

    private static ClaimsUserAuthorization TokenIn(string space) => RightsOf(PersonalTokenIdentity.Of(
        new TokenBearer(
            new IdentifiedPerson(new PersonId("https://id.acme.example", "7f3c"), new PersonStanding("karim", [GroupName.Named(space)!])),
            new TokenScope(new TeamSpaceId(space), TokenAbility.Reading)), "preferred_username"), space);

    private static ClaimsUserAuthorization RightsOf(ClaimsPrincipal user, string space)
    {
        var role = new RoleDecision(new RoleChange(GroupName.Named(space)!, new RoleReplacement(null, SpaceRole.Reader)), new RoleTrace("Nadia", DateTimeOffset.UnixEpoch));
        return new(() => user, "foundry-admins", () => PartnerCompanies.None, () => InstanceRights.Of(InstanceRoles.Of([Domain.Access.SpaceRoles.Of(new TeamSpaceId(space), [role])]), []));
    }

    private IEnumerable<(CatalogueSearchResultKind Kind, string? Method, string? Field)> Found() => found!.Results.Select(result => (result.Kind, result.Operation, result.Field));

    private void Replace(string text, string by)
    {
        Assert.Contains(text, proto, StringComparison.Ordinal);
        proto = proto.Replace(text, by, StringComparison.Ordinal);
    }

    private void Hold(BuiltProto built)
    {
        (proto, descriptor) = (built.Text, built.Descriptor);
        held.Clear();
        Serve([.. built.Methods]);
    }

    private void Serve(params string[] methods)
    {
        foreach (var method in methods)
        {
            held.Dispatch(method, null, null);
        }
    }

    private void Delivered(string example, string method, string origin, ExampleReviewer? reviewer) => reviewed.Add(new DeliveredApiExample(
        new ExampleOfOperation(new OperationKey(method), example),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("boundary-values", null), new ValueList<string>([origin])), new ExampleProof(new ExampleEndorsement(reviewer, clock.Now), null))));

    private InternalCatalogue Catalogue() => InternalCatalogue.Of(
        CatalogueEntries.MostRecentOf([new CatalogueEntry(new ServedApi(Refunds, new ApiProtocol("GRPC")), new ApiImport(owner, new ImportDate(clock.Now)))
            .ExaminedAs(ApiExamples.Of(reviewed) with { ReadWhole = deliveriesReadWhole })]),
        new CataloguePass(new CatalogueTimeline(clock.Now, VersionsInForce.Of([Refunds], [])), ProposedVersions.Of(VersionComparisons.None)));

    private Task ShownAsync(ApiVisibility visibility) => visibilities.RecordAsync(Refunds.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Claire", Team), clock.Now)), Stop);

    private async Task PassAsync()
    {
        var described = (await texts.GrpcOperationsAsync(Refunds, Stop))!;
        await operations.WriteAsync(Refunds, beforeTheContracts ? described with { Grpc = null } : described, new OperationsTraffic(clock.Now, []), [], Stop);
    }

    private Task<ApiOperationViewModel> PageAsync(string? method, IUserAuthorization person) =>
        new ReadApiOperationUseCase(this, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), null, person)
            .HandleAsync(new ReadApiOperationQuery(Refunds.Name, method), Stop);

    private Task<GrpcMethodsViewModel> ListedAsync(IUserAuthorization person) =>
        new ListGrpcMethodsUseCase(this, operations, operations, person).HandleAsync(new ListGrpcMethodsQuery(Refunds.Name), Stop);
}
