using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The SDK repository the command line runs in (EP-007), at <paramref name="repository"/>: read from its manifest
/// (<see cref="SdkManifestJson"/>) and from the .NET tools it pins, the ones its own check generates with; written by a
/// regeneration in the three places it owns, and nowhere else: the folder of the generated code, replaced whole so that what the
/// contract no longer holds goes, the contract Kiota read, and the manifest. A link among the folders or the files it writes is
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

    /// <summary>Writes what a regeneration generated: <paramref name="generated"/>, the contract it was generated from and the manifest.</summary>
    public async Task WriteAsync(SdkRegenerationPlanViewModel plan, SdkContract contract, SdkFiles generated, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(generated);
        var project = SdkProject.Of(contract.Api.Name);
        string[] written = [project.Generated, project.Contract, SdkManifestJson.Path];
        if (written.Select(place => KiotaOnPath.LinkIn(repository, place)).FirstOrDefault(link => link is not null) is { } linked)
        {
            throw new ClientFolderLinkedException(linked);
        }

        var manifest = SdkManifestJson.Regenerated(await TextOfAsync(SdkManifestJson.Path, cancellationToken).ConfigureAwait(false), plan);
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
    }

    private async Task<string> TextOfAsync(string file, CancellationToken cancellationToken)
    {
        var place = Path.Combine(repository, file);
        return File.Exists(place) ? await File.ReadAllTextAsync(place, cancellationToken).ConfigureAwait(false) : throw new SdkManifestUnreadableException(file);
    }
}
