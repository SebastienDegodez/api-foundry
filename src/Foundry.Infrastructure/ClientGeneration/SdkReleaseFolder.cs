using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The version and the changes of an SDK repository (EP-007), read in this working copy: the version from the line
/// <c>&lt;Version&gt;</c> of its project (<see cref="SdkProjectVersion"/>), <c>1.0.0</c> when nothing states one, as .NET builds it;
/// the changes from the contract it holds, by the classifier of Contract governance, whatever versions were skipped. The version
/// the pull request still open states is the team's when it is not the one its manifest says Foundry wrote.
/// </summary>
internal sealed class SdkReleaseFolder(SdkWorkingCopy copy, IContractCompatibilities compatibilities, IContractOperations operations) : ISdkReleasesGateway
{
    /// <summary>The files MSBuild reads by itself above a project, which may state its version too.</summary>
    private static readonly string[] Shared = ["Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props"];

    public async Task<SdkVersions> VersionsAsync(SdkProject project, string commit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(project);
        var stated = await StatedAsync(copy.Repository, project, cancellationToken).ConfigureAwait(false);
        var current = stated is null || (stated.Stated is null && MayBeShared(project)) ? null : stated.Stated ?? SdkVersion.First;
        if (copy.Proposed is null || current is null)
        {
            return new SdkVersions(current);
        }

        var held = await SdkReleaseHeld.ReadAsync(copy, cancellationToken).ConfigureAwait(false);
        var written = SdkVersion.Of(held?.Version ?? string.Empty) ?? current;
        var proposed = await StatedAsync(copy.Proposed, project, cancellationToken).ConfigureAwait(false);
        if (proposed is null || (proposed.Stated is null && held is not null))
        {
            // The team manages it there, or took out the one a regeneration wrote for a property of its own.
            return new SdkVersions(null);
        }

        return new SdkVersions(current, proposed.Stated is null || proposed.Stated == written ? null : new SdkChosenVersion(proposed.Stated, held?.Commit == commit));
    }

    public async Task<SdkChanges> ChangesToAsync(SdkProject project, SdkContract next, IReadOnlyList<SdkGuidedChangeViewModel> guides, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(guides);
        var place = Path.Combine(copy.Repository, project.Contract);
        if (!File.Exists(place))
        {
            return SdkChanges.Unclassified;
        }

        var held = await File.ReadAllTextAsync(place, cancellationToken).ConfigureAwait(false);
        var classified = await compatibilities.ClassifyAsync(held, next.Content, cancellationToken).ConfigureAwait(false);
        if (classified.Compatibility == ContractCompatibilityViewModel.Unavailable)
        {
            return SdkChanges.Unclassified;
        }

        var names = NamesOf(held).Concat(NamesOf(next.Content)).ToLookup(operation => operation.Key, operation => operation.Name);
        var guided = guides.Select(guide => KeyOf(guide.Operation, guide.Part, guide.Location, guide.Kind, guide.Value, guide.Sign)).ToHashSet(StringComparer.Ordinal);
        return SdkChanges.Of(classified.Changes.Select(change => new SdkChange(
            new ClassifiedChange(
                new ChangedPlace(new MigratedOperation(names[change.Operation].LastOrDefault() ?? change.Operation, OperationAddress.Of(change.Operation)), new ChangedPart(change.Part, [.. change.Location])),
                new ClassifiedFact(new ChangedFact(change.Kind, change.Value), new ChangeRuling(change.Sign, change.Verdict))),
            guided.Contains(KeyOf(change.Operation, change.Part, change.Location, change.Kind, change.Value, change.Sign)))));
    }

    private IEnumerable<DescribedOperation> NamesOf(string contract) => operations.Operations(contract)?.Operations ?? [];

    private static string KeyOf(string operation, string part, IReadOnlyList<string> location, string kind, string value, string sign) =>
        string.Join('\0', [operation, part, kind, value, sign, .. location]);

    /// <summary>The version the project of this folder states; none when the team manages it elsewhere.</summary>
    private static async Task<ISdkStatedVersion?> StatedAsync(string folder, SdkProject project, CancellationToken cancellationToken) =>
        SdkStatedVersions.Of(project, (await SdkCheckoutFolder.EncodedAsync(folder, project.File, cancellationToken).ConfigureAwait(false))?.Text ?? string.Empty);

    /// <summary>Whether a file above the project, which MSBuild reads with it, may give it its version.</summary>
    private bool MayBeShared(SdkProject project) => new[] { string.Empty, "src", project.Folder }
        .SelectMany(folder => Shared.Select(file => Path.Combine(copy.Repository, folder, file)))
        .Any(file => File.Exists(file) && SdkProjectVersion.MayComeFrom(File.ReadAllText(file, Encoding.UTF8)));
}

/// <summary>What a regeneration wrote on the pull request still open (EP-007), as the manifest of its branch tells it: the version it deduced, none when the team manages it, the lines of its entry, and the commit of the contract it generated from.</summary>
internal sealed record SdkReleaseHeld(string? Version, IReadOnlyList<string> Entry, string? Commit = null)
{
    /// <summary>None without a pull request, or when its manifest holds nothing of its own: the release the main branch already tells is not its.</summary>
    public static async Task<SdkReleaseHeld?> ReadAsync(SdkWorkingCopy copy, CancellationToken cancellationToken)
    {
        if (copy.Proposed is null || await OfAsync(copy.Proposed, cancellationToken).ConfigureAwait(false) is not { } proposed)
        {
            return null;
        }

        var merged = await OfAsync(copy.Repository, cancellationToken).ConfigureAwait(false);
        return merged is not null && proposed.Is(merged) ? null : proposed;
    }

    /// <summary>Whether both release the same version by the same entry.</summary>
    public bool Is(SdkReleaseHeld other) => Version == other.Version && Entry.SequenceEqual(other.Entry);

    private static async Task<SdkReleaseHeld?> OfAsync(string folder, CancellationToken cancellationToken)
    {
        var place = Path.Combine(folder, SdkManifestJson.Path);
        return File.Exists(place) ? SdkManifestJson.ReleaseOf(await File.ReadAllTextAsync(place, cancellationToken).ConfigureAwait(false)) : null;
    }
}
