using Foundry.Application.Shared;
using Foundry.Application.Design.Published;
using System.Collections.Concurrent;
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads the APIs Microcks has imported through its REST API, with reads only (E1.1, PRD principle 5): the
/// Anti-Corruption Layer that turns Microcks services into <see cref="ImportedApi"/> values and their OpenAPI resource into
/// a <see cref="ContractDocument"/>. The generation of examples also reads the AsyncAPI contract of an Events service the schema of a GraphQL one and the <c>.proto</c> files of a gRPC one
/// (E1.11, <see cref="ExampleContractOfAsync"/>);
/// the catalogue also reads the Events (<c>EVENT</c>), GraphQL (<c>GRAPHQL</c>) and gRPC (<c>GRPC</c>) services, with their protocol
/// (FR-101, <see cref="ServedApisAsync"/>), never the SOAP ones. The
/// repository of an API is the one the importer job of its main artifact reads (<c>GET /api/jobs</c>: its
/// <c>repositoryUrl</c> and <c>serviceRefs</c>; a job of a secondary artifact, such as an APIExamples file, never decides
/// it); a main-artifact importer whose last import failed (<c>lastImportError</c>) no longer names its APIs, so its
/// repository is kept as unlinked for the APIs whose source artifact is its file, which never lose their owner nor become another
/// importer's that way; its labels are the service's <c>metadata.labels</c>, as <c>key=value</c> (API ownership rule);
/// its import date, the service's <c>metadata.lastUpdate</c>, else its <c>metadata.createdOn</c> (FR-102). The service of
/// an API gives the test Foundry proposes (E2.10): its identifier and the path of Microcks' test launcher for it,
/// <c>/tests/create?service=&lt;id&gt;</c>, Foundry never launching it (principles 5 and 7).
/// </summary>
internal sealed class MicrocksRestContracts : IMicrocksContractsGateway, IMicrocksServicesGateway
{
    private const int PageSize = 100;
    private const string Rest = "REST";
    private const string Events = "EVENT";
    private const string GraphQl = "GRAPHQL";
    private const string Grpc = "GRPC";
    private const string OpenApi = "OPEN_API_SPEC";
    private const string TestLauncher = "/tests/create?service=";

    /// <summary>The protocol of each service type the catalogue lists.</summary>
    private static readonly Dictionary<string, ImportedApiProtocol> Protocols = new(StringComparer.Ordinal)
    {
        [Rest] = ImportedApiProtocol.Rest,
        [Events] = ImportedApiProtocol.Events,
        [GraphQl] = ImportedApiProtocol.GraphQl,
        [Grpc] = ImportedApiProtocol.Grpc,
    };

    /// <summary>The contract examples are generated from, by service type (E1.11).</summary>
    private static readonly Dictionary<string, string> Contracts = new(StringComparer.Ordinal) { [Rest] = OpenApi, [Events] = "ASYNC_API_SPEC", [GraphQl] = "GRAPHQL_SCHEMA", [Grpc] = "PROTOBUF_SCHEMA" };

    private static readonly long EarliestMilliseconds = DateTimeOffset.MinValue.ToUnixTimeMilliseconds();
    private static readonly long LatestMilliseconds = DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

    private static readonly Uri GitHubApi = new("https://api.github.com");
    private static readonly Uri AzureDevOps = new("https://dev.azure.com");

    private readonly MicrocksReads reads;
    private readonly ImporterRepositories repositories;
    private readonly IImporterLog log;
    private readonly ConcurrentDictionary<string, byte> warned = new();

    public MicrocksRestContracts(Uri microcks, TimeSpan timeout, MicrocksServiceAccount serviceAccount)
        : this(microcks, timeout, serviceAccount, new ImporterRepositories(GitHubApi, AzureDevOps), new ConsoleImporterLog())
    {
    }

    public MicrocksRestContracts(Uri microcks, TimeSpan timeout, MicrocksServiceAccount serviceAccount, ImporterRepositories repositories, IImporterLog log)
        : this(new MicrocksReads(microcks, timeout, serviceAccount), repositories, log)
    {
    }

    public MicrocksRestContracts(MicrocksReads reads, ImporterRepositories repositories, IImporterLog log)
    {
        this.reads = reads;
        this.repositories = repositories;
        this.log = log;
    }

    public async ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        ImportedApisOf(await RestServicesAsync(cancellationToken).ConfigureAwait(false), await MainJobsAsync(cancellationToken).ConfigureAwait(false));

    public async ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        ImportedApisOf(
            ProtocolledServices(await ServicesAsync(cancellationToken).ConfigureAwait(false)),
            await MainJobsAsync(cancellationToken).ConfigureAwait(false));

    public async ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ServiceOfApi(await RestServicesAsync(cancellationToken).ConfigureAwait(false), api) is { } service
            ? await ContractAsync(service, api, cancellationToken).ConfigureAwait(false)
            : null;

    public async ValueTask<ContractDocument?> ExampleContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ServiceOfApi(await ServicesAsync(cancellationToken).ConfigureAwait(false), api) is { } service && Contracts.TryGetValue(service.Path("type").AsText(), out var written)
            ? ExampleContractIn(ResourcesOf(await reads.GetAsync(ResourcesPath(service), cancellationToken).ConfigureAwait(false), written), written, api)
            : null;

    /// <summary>The contract these resources hold: for a gRPC service, its file, the only one without a <c>path</c>, then those it imports.</summary>
    private static ContractDocument ExampleContractIn(List<JsonTree> resources, string written, ApiIdentity api) => written == Contracts[Grpc]
        ? new ContractDocument(api.Name.Value, new GrpcContractText(api.Name.Value,
            [.. resources.OrderBy(resource => resource.Path("path").AsText(string.Empty).Length > 0).Select(resource => resource.Path("content").AsText())]).Text())
        : DocumentOf(resources, api);

    public async ValueTask<MicrocksService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ServiceIn(await RestServicesAsync(cancellationToken).ConfigureAwait(false), api);

    private static List<JsonTree> ProtocolledServices(List<JsonTree> services) =>
        [.. services.Where(service => Protocols.ContainsKey(service.Path("type").AsText()))];

    private static JsonTree? ServiceOfApi(List<JsonTree> services, ApiIdentity api) =>
        services.FirstOrDefault(candidate => Identity(candidate) == api);

    private static MicrocksService? ServiceIn(List<JsonTree> services, ApiIdentity api) =>
        ServiceOfApi(services, api) is { } service
        && service.Path("id").AsText() is { Length: > 0 } identifier && !string.IsNullOrWhiteSpace(identifier)
            ? new MicrocksService(identifier, new Uri(TestLauncher + Uri.EscapeDataString(identifier), UriKind.Relative))
            : null;

    private async Task<List<JsonTree>> MainJobsAsync(CancellationToken cancellationToken) =>
        [.. (await AllAsync(number => $"/api/jobs?page={number}&size={PageSize}", cancellationToken).ConfigureAwait(false))
            .Where(job => job.Path("mainArtifact").AsBoolean(true))];

    private List<ImportedApi> ImportedApisOf(List<JsonTree> services, List<JsonTree> jobs)
    {
        var unlinked = UnlinkedRepositories(jobs, services);
        var imported = ImporterRepositoriesOf(
            jobs,
            UnlinkedRepositories([.. jobs.Where(job => job.Path("active").AsBoolean(false))], services).Keys.ToHashSet(),
            unlinked);
        var files = ContractFilesOf(jobs);
        return [.. services.Select(service => Imported(service, imported, unlinked) with { ContractFiles = files.GetValueOrDefault(Identity(service)) ?? [] })];
    }

    /// <summary>The files the main-artifact importers of each API read, those of the active importers first (EP-007).</summary>
    private Dictionary<ApiIdentity, List<PublishedContractFile>> ContractFilesOf(List<JsonTree> jobs) =>
        jobs.OrderByDescending(job => job.Path("active").AsBoolean(false))
            .SelectMany(job => job.Path("serviceRefs").Elements().Select(service => (Api: Identity(service), File: repositories.FileOf(job.Path("repositoryUrl").AsText()))))
            .Where(read => read.File is not null)
            .GroupBy(read => read.Api, read => read.File!)
            .ToDictionary(files => files.Key, files => files.Distinct().ToList());

    private static ImportedApi Imported(JsonTree service, Dictionary<ApiIdentity, List<RepositoryName>> imported, Dictionary<ApiIdentity, List<RepositoryName>> unlinked)
    {
        var api = Identity(service);
        return new ImportedApi(api, imported.GetValueOrDefault(api) ?? [], Labels(service), unlinked.GetValueOrDefault(api) ?? [])
        {
            ImportedAt = Instant(service.Path("metadata").Path("lastUpdate")) ?? Instant(service.Path("metadata").Path("createdOn")),
            Protocol = Protocols[service.Path("type").AsText()],
        };
    }

    /// <summary>
    /// An instant of a service's metadata, as Microcks writes it: milliseconds since the epoch, or ISO-8601 text; none
    /// when absent or unreadable. Microcks updates <c>lastUpdate</c> at each import of the main artifact, and also when
    /// someone edits the labels or the annotations of the service in Microcks; <c>createdOn</c> keeps the first import.
    /// </summary>
    internal static DateTimeOffset? Instant(JsonTree field)
    {
        if (field.IsTextual && DateTimeOffset.TryParse(field.AsText(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var written))
        {
            return written;
        }

        var milliseconds = field.AsLong(long.MinValue);
        return milliseconds >= EarliestMilliseconds && milliseconds <= LatestMilliseconds ? DateTimeOffset.FromUnixTimeMilliseconds(milliseconds) : null;
    }

    private async Task<ContractDocument> ContractAsync(JsonTree service, ApiIdentity api, CancellationToken cancellationToken) =>
        DocumentOf(ResourcesOf(await reads.GetAsync(ResourcesPath(service), cancellationToken).ConfigureAwait(false), OpenApi), api);

    private static string ResourcesPath(JsonTree service) => "/api/resources/service/" + Uri.EscapeDataString(service.Path("id").AsText());

    private static List<JsonTree> ResourcesOf(JsonTree answer, string written) =>
        [.. answer.Elements().Where(resource => resource.Path("type").AsText() == written)];

    private static ContractDocument DocumentOf(List<JsonTree> resources, ApiIdentity api)
    {
        // The main artifact wins; among equals, the first.
        var contract = resources.Count == 0
            ? throw new ContractNotSupportedException(api.DisplayName())
            : resources.FirstOrDefault(resource => resource.Path("mainArtifact").AsBoolean(false), resources[0]);
        return new ContractDocument(contract.Path("name").AsText(), contract.Path("content").AsText());
    }

    private async Task<List<JsonTree>> RestServicesAsync(CancellationToken cancellationToken) =>
        [.. (await ServicesAsync(cancellationToken).ConfigureAwait(false)).Where(service => service.Path("type").AsText() == Rest)];

    /// <summary>The services but the mocks of the partners, which stand for an API already listed (FR-604).</summary>
    private async Task<List<JsonTree>> ServicesAsync(CancellationToken cancellationToken) =>
        [.. (await AllAsync(number => $"/api/services?page={number}&size={PageSize}", cancellationToken).ConfigureAwait(false)).Where(service => !MicrocksPartnerMocks.IsOne(service))];

    /// <summary>
    /// The repositories of each API its main-artifact importers name: the active importers' when one names a repository,
    /// all of them when several do; otherwise the switched-off importers', so that stopping the refresh of an importer
    /// never leaves its API without owner, unless an active importer whose last import failed may import it: the switched-off
    /// importers' repositories are then added to its <paramref name="unlinked"/> ones instead, so that they never take the
    /// API over nor leave it without owner (whether a repository is bound is decided by the application, not here). An
    /// importer of a secondary artifact never decides an owner.
    /// </summary>
    private Dictionary<ApiIdentity, List<RepositoryName>> ImporterRepositoriesOf(
        List<JsonTree> jobs,
        HashSet<ApiIdentity> activelyUnlinked,
        Dictionary<ApiIdentity, List<RepositoryName>> unlinked)
    {
        var active = new Dictionary<ApiIdentity, List<RepositoryName>>();
        var inactive = new Dictionary<ApiIdentity, List<RepositoryName>>();
        foreach (var job in jobs)
        {
            var target = job.Path("active").AsBoolean(false) ? active : inactive;
            if (Named(job) is { } repository)
            {
                job.Path("serviceRefs").Elements().Select(Identity).ToList().ForEach(api => Append(target, api, [repository]));
            }
        }
        foreach (var entry in inactive.Where(entry => !active.ContainsKey(entry.Key)))
        {
            var target = activelyUnlinked.Contains(entry.Key) ? unlinked : active;
            Append(target, entry.Key, entry.Value);
        }
        return active;
    }

    /// <summary>
    /// The repositories of main-artifact importers that lost their link to the APIs they import, by the APIs they may
    /// import (fail closed, API ownership rule). Before each import, Microcks forgets the services a job imported and
    /// only names them again once the import succeeds: a failed import (the repository or its token unreachable) leaves
    /// the job with its repository URL, an import error (<c>lastImportError</c>) and no <c>serviceRefs</c>, whether the
    /// job is still active or switched off since. Only such a job is unlinked: one created and never run has no error and
    /// unlinks nothing, so creating an importer never takes an API from anyone. It may import the services whose
    /// <c>sourceArtifact</c> is the artifact name Microcks gives its URL (what follows its last <c>/</c>); when no service
    /// has that name, it unlinks nothing, with a warning.
    /// </summary>
    private Dictionary<ApiIdentity, List<RepositoryName>> UnlinkedRepositories(List<JsonTree> jobs, List<JsonTree> services)
    {
        var unlinked = new Dictionary<ApiIdentity, List<RepositoryName>>();
        var failed = jobs.Where(job => !job.Path("serviceRefs").Elements().Any() && !string.IsNullOrWhiteSpace(job.Path("lastImportError").AsText()));
        foreach (var job in failed)
        {
            if (Named(job) is { } repository)
            {
                MayImport(job, services).ToList().ForEach(service => Append(unlinked, Identity(service), [repository]));
            }
        }
        return unlinked;
    }

    /// <summary>The services a failed job may import, with a warning once per importer (its name, never its URL nor Microcks' error, which may quote it).</summary>
    private List<JsonTree> MayImport(JsonTree job, List<JsonTree> services)
    {
        var url = job.Path("repositoryUrl").AsText();
        var artifact = url[(url.LastIndexOf('/') + 1)..];
        var named = services.Where(service => service.Path("sourceArtifact").AsText() == artifact).ToList();
        var importer = LoggedText.Printable(job.Path("name").AsText());
        if (warned.TryAdd("unlinked\n" + job.Path("id").AsText(importer), 0))
        {
            log.Warn($"The Microcks importer {importer} failed its last import: {UnlinkedWarning(named.Count)} (API ownership rule).");
        }
        return named;
    }

    private static string UnlinkedWarning(int services) =>
        services == 0
            ? "no service carries its file name, so it gives no API an unknown owner"
            : services + " API(s) it may import have no known owner until it imports again";

    /// <summary>The repository this importer job names; when it names none, a warning once per importer (its name and why, never its URL), since its APIs then have no owner.</summary>
    private RepositoryName? Named(JsonTree job)
    {
        var url = job.Path("repositoryUrl").AsText();
        var named = repositories.Of(url);
        var importer = LoggedText.Printable(job.Path("name").AsText());
        if (named is null && !string.IsNullOrWhiteSpace(url) && warned.TryAdd(job.Path("id").AsText(importer) + "\n" + url, 0))
        {
            log.Warn($"The Microcks importer {importer} names no repository: {repositories.UnnamedReason(url)}. The APIs it imports have no owner until an administrator assigns them (API ownership rule).");
        }
        return named;
    }

    /// <summary>Every page of a listing, each read until one is not full.</summary>
    private async Task<List<JsonTree>> AllAsync(Func<int, string> pages, CancellationToken cancellationToken)
    {
        var all = new List<JsonTree>();
        var page = (await reads.GetAsync(pages(0), cancellationToken).ConfigureAwait(false)).Elements().ToList();
        var number = 1;
        while (page.Count == PageSize)
        {
            all.AddRange(page);
            page = [.. (await reads.GetAsync(pages(number), cancellationToken).ConfigureAwait(false)).Elements()];
            number++;
        }
        all.AddRange(page);
        return all;
    }

    private static void Append(Dictionary<ApiIdentity, List<RepositoryName>> target, ApiIdentity api, IEnumerable<RepositoryName> repositories)
    {
        if (!target.TryGetValue(api, out var known))
        {
            target[api] = known = [];
        }
        known.AddRange(repositories);
    }

    private static List<string> Labels(JsonTree service) =>
        [.. service.Path("metadata").Path("labels").Properties().Select(label => label.Key + "=" + label.Value.AsText()).Order(StringComparer.Ordinal)];

    private static ApiIdentity Identity(JsonTree service) => ApiIdentity.Of(service.Path("name").AsText(), service.Path("version").AsText());
}
