using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The version of the project and the head entry of the changelog of an SDK repository (EP-007), the only two things a
/// regeneration writes in files of the team. With a pull request still open, both files start from its branch, so that what the
/// team wrote there stays: an entry deduced again as it was is left as the team made it, otherwise it replaces the one of the
/// last regeneration. The project always states the version the pull request is told to release.
/// </summary>
internal sealed class SdkReleaseWriting(SdkWorkingCopy copy, SdkProject project)
{
    /// <summary>The files to write once this is released; one of no content is not to be there.</summary>
    public async Task<IReadOnlyList<SdkWrittenFile>> ReleasedAsync(SdkRelease release, IReadOnlyList<string> entry, CancellationToken cancellationToken)
    {
        var held = await SdkReleaseHeld.ReadAsync(copy, cancellationToken).ConfigureAwait(false);
        if (held is not null && held.Is(new SdkReleaseHeld(release.Deduced?.Value, entry)))
        {
            return [await VersionedAsync(release.Next, cancellationToken).ConfigureAwait(false), await AsItIsAsync(SdkProject.Changelog, cancellationToken).ConfigureAwait(false)];
        }

        var heading = SdkReleaseNotes.HeadingOf(release);
        var main = await ChangelogAsync(copy.Repository, cancellationToken).ConfigureAwait(false);
        return
        [
            await VersionedAsync(release.Next, cancellationToken).ConfigureAwait(false),
            await ChroniclingAsync(changelog => held is null ? changelog.Headed(heading, entry) : changelog.Replaced(held.Entry, main, heading, entry), cancellationToken).ConfigureAwait(false),
        ];
    }

    /// <summary>The files to write when the pull request still open has nothing to release any more: what the team wrote on it, without the version nor the entry of Foundry.</summary>
    public async Task<IReadOnlyList<SdkWrittenFile>> WithdrawnAsync(SdkVersions versions, CancellationToken cancellationToken)
    {
        if (await SdkReleaseHeld.ReadAsync(copy, cancellationToken).ConfigureAwait(false) is not { } held)
        {
            return await AsTheyAreAsync(cancellationToken).ConfigureAwait(false);
        }

        var main = await ChangelogAsync(copy.Repository, cancellationToken).ConfigureAwait(false);
        return
        [
            await VersionedAsync(versions.Chosen?.Version ?? versions.Current, cancellationToken).ConfigureAwait(false),
            await ChroniclingAsync(changelog => changelog.Withdrawn(held.Entry, main), cancellationToken).ConfigureAwait(false),
        ];
    }

    private string Folder => copy.Proposed ?? copy.Repository;

    /// <summary>The files of the branch of the pull request, as the team left them.</summary>
    private async Task<IReadOnlyList<SdkWrittenFile>> AsTheyAreAsync(CancellationToken cancellationToken) =>
        copy.Proposed is null ? [] : [await AsItIsAsync(project.File, cancellationToken).ConfigureAwait(false), await AsItIsAsync(SdkProject.Changelog, cancellationToken).ConfigureAwait(false)];

    private async Task<SdkWrittenFile> AsItIsAsync(string path, CancellationToken cancellationToken)
    {
        var place = Path.Combine(Folder, path);
        return new SdkWrittenFile(path, File.Exists(place) ? await File.ReadAllBytesAsync(place, cancellationToken).ConfigureAwait(false) : null);
    }

    /// <summary>The project once it states this version; as it is when it already does, or when the team manages it.</summary>
    private async Task<SdkWrittenFile> VersionedAsync(SdkVersion? version, CancellationToken cancellationToken)
    {
        var file = await SdkCheckoutFolder.EncodedAsync(Folder, project.File, cancellationToken).ConfigureAwait(false);
        return version is not null && file is not null && SdkStatedVersions.Of(project, file.Text) is { } stated && stated.Stated != version
            ? new SdkWrittenFile(project.File, file.With(stated.With(version)))
            : await AsItIsAsync(project.File, cancellationToken).ConfigureAwait(false);
    }

    private async Task<SdkWrittenFile> ChroniclingAsync(Func<SdkChangelog, string> written, CancellationToken cancellationToken)
    {
        var file = await SdkCheckoutFolder.EncodedAsync(Folder, SdkProject.Changelog, cancellationToken).ConfigureAwait(false);
        var text = written(await ChangelogAsync(Folder, cancellationToken).ConfigureAwait(false));
        return new SdkWrittenFile(SdkProject.Changelog, (file ?? EncodedText.Of([])!).With(text));
    }

    /// <summary>The changelog of this folder; refused with <see cref="SdkChangelogUnreadableException"/> when its bytes spell no text, rather than written in two encodings.</summary>
    private static async Task<SdkChangelog> ChangelogAsync(string folder, CancellationToken cancellationToken)
    {
        var file = await SdkCheckoutFolder.EncodedAsync(folder, SdkProject.Changelog, cancellationToken).ConfigureAwait(false);
        return file is null && File.Exists(Path.Combine(folder, SdkProject.Changelog)) ? throw new SdkChangelogUnreadableException() : new SdkChangelog(file?.Text);
    }
}

/// <summary>A file of the team a regeneration writes: its path, and its bytes; none when it is not to be there.</summary>
internal sealed record SdkWrittenFile(string Path, byte[]? Content);
