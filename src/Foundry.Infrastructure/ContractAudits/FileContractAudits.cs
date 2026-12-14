using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The last audit of each contract, per team space, and the repository its git contracts were read from, kept on disk so
/// that they survive a restart and every replica sharing the directory sees the same ones (E1.9, PRD §11 Scalability): one
/// JSON document per team space in <c>&lt;directory&gt;/&lt;team space&gt;/audits.json</c>. Each change reads the document
/// and writes the next one beside it, then moves it in place, under a <see cref="Lock"/> of the process and an exclusive
/// lock of <c>audits.lock</c> for the other replicas: two replicas never lose each other's audits, a reader sees the former
/// or the next document whole, and a crash while writing keeps the former. A document it cannot read (written by a later
/// version) counts as no audit and is reported to <c>skipped</c>: the next audit writes it again. A team space reads only
/// its own document (§11 Isolation).
/// </summary>
public sealed class FileContractAudits : IContractAuditsGateway
{
    private const string FileName = "audits.json";
    private const string LockName = "audits.lock";

    private readonly string directory;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public FileContractAudits(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Replace(TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(audited);
        var file = FileOf(teamSpaceId);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        gate.Wait();
        try
        {
            using var exclusive = StoreFiles.Open(Path.Combine(Path.GetDirectoryName(file)!, LockName), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            var next = Replaced(Read(file), source, readFrom, audited);
            StoreFiles.Replace(file, JsonSerializer.SerializeToUtf8Bytes(StoredAudits.Of(next), StoredAuditsJson.Default.StoredAudits));
        }
        finally
        {
            gate.Release();
        }
    }

    public AuditsKept Kept(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = FileOf(teamSpaceId);
        var gate = StoreFiles.InProcess(file);
        gate.Wait();
        try
        {
            return Read(file);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask ReplaceAsync(
        TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(audited);
        var file = FileOf(teamSpaceId);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var exclusive = await StoreFiles.OpenAsync(
                Path.Combine(Path.GetDirectoryName(file)!, LockName), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, cancellationToken).ConfigureAwait(false);
            var next = Replaced(await ReadAsync(file, cancellationToken).ConfigureAwait(false), source, readFrom, audited);
            await StoreFiles.ReplaceAsync(file, JsonSerializer.SerializeToUtf8Bytes(StoredAudits.Of(next), StoredAuditsJson.Default.StoredAudits), cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = FileOf(teamSpaceId);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadAsync(file, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// The audits of the other sources, then those of this one, by contract (a contract audited again keeps its place, with
    /// its last audit); the repository changes only with the git source.
    /// </summary>
    internal static AuditsKept Replaced(AuditsKept kept, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited)
    {
        var byKey = new OrderedDictionary<string, ContractAudited>(StringComparer.Ordinal);
        foreach (var audit in kept.Audits.Where(previous => previous.Source() != source).Concat(audited))
        {
            byKey[audit.Key()] = audit;
        }

        return new AuditsKept([.. byKey.Values], source == SourceKind.Git ? readFrom : kept.ReadFrom);
    }

    private AuditsKept Read(string file)
    {
        StoreFiles.RefuseLinks(file);
        if (!File.Exists(file) && !Directory.Exists(file))
        {
            return StoredAudits.None;
        }

        byte[] content;
        try
        {
            content = File.ReadAllBytes(file);
        }
        catch (FileNotFoundException)
        {
            return StoredAudits.None;
        }

        return Recalled(file, content);
    }

    /// <summary>The asynchronous form of <see cref="Read"/>: the document is read without blocking the thread.</summary>
    private async ValueTask<AuditsKept> ReadAsync(string file, CancellationToken cancellationToken)
    {
        StoreFiles.RefuseLinks(file);
        if (!File.Exists(file) && !Directory.Exists(file))
        {
            return StoredAudits.None;
        }

        byte[] content;
        try
        {
            content = await File.ReadAllBytesAsync(file, cancellationToken).ConfigureAwait(false);
        }
        catch (FileNotFoundException)
        {
            return StoredAudits.None;
        }

        return Recalled(file, content);
    }

    /// <summary>The audits a document keeps; none when it cannot be read, told to <c>skipped</c>.</summary>
    private AuditsKept Recalled(string file, byte[] content)
    {
        try
        {
            return JsonSerializer.Deserialize(content, StoredAuditsJson.Default.StoredAudits)?.Kept() ?? StoredAudits.None;
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract (Sebastien, 2026-12-06)
            skipped($"Ignored the unreadable audits {file}: {unreadable.Message}");
            return StoredAudits.None;
        }
    }

    private string FileOf(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, FileName);
}

/// <summary>The audits of one team space as a file. Additions only.</summary>
internal sealed record StoredAudits(List<StoredAudit> Audits, StoredRepository? Repository = null)
{
    internal static AuditsKept None => new([], null);

    internal static StoredAudits Of(AuditsKept kept) =>
        new([.. kept.Audits.Select(StoredAudit.Of)], kept.ReadFrom is { } repository ? StoredRepository.Of(repository) : null);

    internal AuditsKept Kept() => new([.. Audits.Select(audit => audit.Audited())], Repository?.RepositoryName());
}

/// <summary>The repository git audits were read from: its forge as a constant name (<c>GITHUB</c>, <c>AZURE_DEVOPS</c>).</summary>
internal sealed record StoredRepository(string Forge, string Name)
{
    private static readonly Forge[] Forges = [Domain.SharedKernel.Forge.GitHub, Domain.SharedKernel.Forge.AzureDevOps];

    internal static StoredRepository Of(RepositoryName repository) =>
        new(StoreFiles.ConstantName(repository.Forge.Identifier), repository.Value);

    internal RepositoryName RepositoryName() => new(StoreFiles.Named(Forge, Forges, forge => forge.Identifier), Name);
}

/// <summary>One audited contract, its ruleset and its findings; kinds as constant names (<c>GIT</c>, <c>ERROR_RESPONSES</c>).</summary>
internal sealed record StoredAudit(string Api, string Version, string Source, string Artifact, StoredRule Ruleset,
    List<StoredRule> Disabled, List<StoredFinding> Findings, string AuditedAt)
{
    private static readonly SourceKind[] Sources = [SourceKind.Microcks, SourceKind.Git, SourceKind.File];

    internal static StoredAudit Of(ContractAudited audited)
    {
        var contract = audited.Audit.Contract;
        var report = audited.Audit.Report;
        return new(contract.Api.Name.Value, contract.Api.Version.Value, StoreFiles.ConstantName(contract.Origin.Source.Identifier),
            contract.Origin.Artifact, StoredRule.Of(report.Ruleset.Identity), [.. report.Ruleset.Disabled.Values.Select(StoredRule.Of)],
            [.. report.Findings.Values.Select(StoredFinding.Of)], StoreFiles.InstantText(audited.AuditedAt));
    }

    internal ContractAudited Audited() => new(
        new ContractAudit(
            new AuditedContract(ApiIdentity.Of(Api, Version), new ContractOrigin(StoreFiles.Named(Source, Sources, source => source.Identifier), Artifact)),
            new AuditReport(
                new AuditedRuleset(Ruleset.Identity(), new DisabledRules([.. Disabled.Select(rule => rule.Identity())])),
                new Findings([.. Findings.Select(found => found.Finding())]))),
        StoreFiles.Instant(AuditedAt));
}

/// <summary>A versioned rule or ruleset.</summary>
internal sealed record StoredRule(string Id, int Version)
{
    internal static StoredRule Of(RuleIdentity identity) => new(identity.Id, identity.Version);

    internal RuleIdentity Identity() => new(Id, Version);
}

/// <summary>One finding: the rule it cites and what that rule saw.</summary>
internal sealed record StoredFinding(StoredRule Rule, string Family, string Level, List<string> Arguments, List<StoredPlace> Places)
{
    private static readonly RuleFamily[] Families =
        [RuleFamily.Validity, RuleFamily.ErrorResponses, RuleFamily.Examples, RuleFamily.Naming, RuleFamily.Security];

    private static readonly RuleLevel[] Levels = [RuleLevel.Error, RuleLevel.Warning];

    internal static StoredFinding Of(Finding finding) => new(
        StoredRule.Of(finding.Citation.Rule.Identity), StoreFiles.ConstantName(finding.Citation.Rule.Family.Identifier),
        StoreFiles.ConstantName(finding.Citation.Level.Identifier), [.. finding.Observation.Arguments.Values],
        [.. finding.Observation.Locations.Values.Select(StoredPlace.Of)]);

    internal Finding Finding() => new(
        new RuleCitation(new RuleDescriptor(Rule.Identity(), StoreFiles.Named(Family, Families, family => family.Identifier)),
            StoreFiles.Named(Level, Levels, level => level.Identifier)),
        new Observation(new FindingArguments([.. Arguments]), new Locations(Places.Select(place => place.Location()))));
}

/// <summary>Where a finding is written in its contract.</summary>
internal sealed record StoredPlace(string Site, string Kind, int Line)
{
    private static readonly SiteKind[] Kinds = [SiteKind.Operation, SiteKind.Component];

    internal static StoredPlace Of(Location location) =>
        new(location.Site.Name, StoreFiles.ConstantName(location.Site.Kind.Identifier), location.Line.Number);

    internal Location Location() => Domain.Contract.Location.Of(new Site(Site, StoreFiles.Named(Kind, Kinds, kind => kind.Identifier)), Line);
}

/// <summary>The JSON of an audits document, generated at build time (Native AOT, no reflection): camel-case names, every field but the repository required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredAudits))]
internal sealed partial class StoredAuditsJson : JsonSerializerContext;
