using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The SDK repository the command line runs in (EP-007), at <paramref name="repository"/>: read from its manifest
/// (<see cref="SdkManifestJson"/>) and from the .NET tools it pins, the ones its own check generates with; written by a
/// regeneration in the three places it owns: the folder of the generated code, replaced whole so that what the
/// contract no longer holds goes, the contract Kiota read, and the manifest; and in the two lines of the team's files the manifest
/// declares, the version of the project and the head entry of the changelog (<see cref="SdkReleaseWriting"/>). A link among the folders or the files it writes is
/// refused before anything is, with <see cref="ClientFolderLinkedException"/>.
/// </summary>
internal sealed class SdkCheckoutFolder(string repository) : ISdkCheckoutGateway
{
    public async Task<SdkCheckout> ReadAsync(CancellationToken cancellationToken)
    {
        var tools = SdkManifestJson.Parsed(await TextOfAsync(DotnetSdkTemplate.ToolsPath, cancellationToken).ConfigureAwait(false));
        var kiota = SdkManifestJson.TextOf(((tools?["tools"] as JsonObject)?[DotnetSdkTemplate.KiotaTool] as JsonObject)?["version"]);
        if (string.IsNullOrWhiteSpace(kiota))
        {
            throw new SdkManifestUnreadableException(DotnetSdkTemplate.ToolsPath);
        }

        var (held, language) = SdkManifestJson.HeldOf(await TextOfAsync(SdkManifestJson.Path, cancellationToken).ConfigureAwait(false))
            ?? throw new SdkManifestUnreadableException(SdkManifestJson.Path);
        return new SdkCheckout(held, new SdkToolchain(language, GeneratorVersion.Of(kiota)));
    }

    /// <summary>
    /// Writes what a regeneration generated: <paramref name="generated"/>, the contract it was generated from, the manifest, and the
    /// version and the entry of what it releases, whose guides are on the page <paramref name="guides"/>; everything is computed
    /// before anything is written.
    /// </summary>
    public async Task WriteAsync(SdkGeneratedPlan plan, SdkFiles generated, string? proposed, string guides, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(generated);
        var (contract, release) = (plan.Contract, plan.Release);
        var project = SdkProject.Of(contract.Api.Name);
        RequireNoLink(project.Generated, project.Contract, SdkManifestJson.Path, project.File, SdkProject.Changelog);
        var held = await TextOfAsync(SdkManifestJson.Path, cancellationToken).ConfigureAwait(false);
        var copy = new SdkWorkingCopy(repository, proposed);
        var entry = new SdkReleaseNotes(guides).Of(contract, release.Changes, await ComparedAsync(plan, held, generated, cancellationToken).ConfigureAwait(false),
            (await SdkReleaseHeld.ReadAsync(copy, cancellationToken).ConfigureAwait(false))?.Entry ?? []);
        var released = await new SdkReleaseWriting(copy, project).ReleasedAsync(release, entry, cancellationToken).ConfigureAwait(false);
        var manifest = SdkManifestJson.Regenerated(held, plan.Plan, new SdkReleaseHeld(release.Deduced?.Value, entry));
        var folder = Path.Combine(repository, project.Generated);
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }

        foreach (var file in generated.All.Append(new SdkFile(project.Contract, contract.Content)).Append(new SdkFile(SdkManifestJson.Path, manifest)))
        {
            var place = Path.Combine(repository, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(place)!);
            await File.WriteAllTextAsync(place, file.Content, cancellationToken).ConfigureAwait(false);
        }

        await WriteAsync(released, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Writes the team's files of the pull request still open, without the version nor the entry of a regeneration: the main branch is already generated from the contract in force.</summary>
    public async Task WithdrawAsync(ApiName api, SdkVersions versions, string proposed, CancellationToken cancellationToken)
    {
        var project = SdkProject.Of(api);
        RequireNoLink(project.File, SdkProject.Changelog);
        await WriteAsync(await new SdkReleaseWriting(new SdkWorkingCopy(repository, proposed), project).WithdrawnAsync(versions, cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The text of a file of this folder and how its bytes spell it; none when it is missing or its bytes spell no text.</summary>
    internal static async Task<EncodedText?> EncodedAsync(string folder, string file, CancellationToken cancellationToken)
    {
        var place = Path.Combine(folder, file);
        return File.Exists(place) ? EncodedText.Of(await File.ReadAllBytesAsync(place, cancellationToken).ConfigureAwait(false)) : null;
    }

    private async Task WriteAsync(IReadOnlyList<SdkWrittenFile> files, CancellationToken cancellationToken)
    {
        foreach (var file in files)
        {
            var place = Path.Combine(repository, file.Path);
            if (file.Content is { } content)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(place)!);
                await File.WriteAllBytesAsync(place, content, cancellationToken).ConfigureAwait(false);
                continue;
            }

            File.Delete(place);
        }
    }

    private void RequireNoLink(params string[] places)
    {
        if (places.Select(place => KiotaClients.LinkIn(repository, place)).FirstOrDefault(link => link is not null) is { } linked)
        {
            throw new ClientFolderLinkedException(linked);
        }
    }

    /// <summary>What is generated, compared with what the repository holds, before it is replaced.</summary>
    private async Task<SdkGeneration> ComparedAsync(SdkGeneratedPlan plan, string manifest, SdkFiles generated, CancellationToken cancellationToken)
    {
        var project = SdkProject.Of(plan.Contract.Api.Name);
        var contract = Path.Combine(repository, project.Contract);
        var kiota = GeneratorVersion.Of(plan.Plan.GeneratorVersion);
        return new SdkGeneration(
            !File.Exists(contract) || await File.ReadAllTextAsync(contract, cancellationToken).ConfigureAwait(false) != plan.Contract.Content,
            !CodeOf(await HeldAsync(project, cancellationToken).ConfigureAwait(false)).SetEquals(CodeOf(generated.All)),
            SdkManifestJson.HeldOf(manifest)?.Held.Generator == kiota ? null : kiota);
    }

    private async Task<IReadOnlyList<SdkFile>> HeldAsync(SdkProject project, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(repository, project.Generated);
        var held = new List<SdkFile>();
        foreach (var file in Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories) : [])
        {
            held.Add(new SdkFile(Path.GetRelativePath(repository, file).Replace('\\', '/'), await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false)));
        }

        return held;
    }

    /// <summary>The code of the C# files among these, without its documentation comments, its line ends nor the address of the mock, which names the version of the contract.</summary>
    private static HashSet<SdkFile> CodeOf(IEnumerable<SdkFile> files) =>
    [
        .. files.Where(file => file.Path.EndsWith(".cs", StringComparison.Ordinal)).Select(file => file with
        {
            Content = string.Join('\n', file.Content.Split('\n').Select(line => line.Trim()).Where(line => !line.StartsWith("///", StringComparison.Ordinal) && !line.StartsWith("RequestAdapter.BaseUrl = \"", StringComparison.Ordinal))),
        }),
    ];

    private async Task<string> TextOfAsync(string file, CancellationToken cancellationToken)
    {
        var place = Path.Combine(repository, file);
        return File.Exists(place) ? await File.ReadAllTextAsync(place, cancellationToken).ConfigureAwait(false) : throw new SdkManifestUnreadableException(file);
    }
}

/// <summary>A plan that has something to generate (EP-007): the contract and what it releases.</summary>
internal sealed record SdkGeneratedPlan(SdkRegenerationPlanViewModel Plan, SdkContract Contract, SdkRelease Release);
