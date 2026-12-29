using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="ISdkProjectsGateway"/> (EP-007): the code of the SDK written by the Kiota the instance runs, through
/// <c>KiotaOnPath</c> as for <c>foundry client generate</c>, with the options of the project (<c>-o src/AcmePayments.Client/Generated
/// -c AcmePaymentsClient -n AcmePayments.Client</c>), in a folder of its own that is removed after. Kiota reads the contract at
/// its place in the repository (<c>contract/acme-payments.yaml</c>), which its lock <c>kiota-lock.json</c> thus names relative to
/// the code; every file Kiota wrote is read back as it wrote it, its log <c>.kiota.log</c> left out. The files created once
/// come from the model of <see cref="SdkTemplate"/>.
/// </summary>
internal sealed class KiotaSdkProjects(Func<ApiClientPlanViewModel, string, CancellationToken, Task> generate, IPinnedClientGenerator pinned, SdkRegenerationSettings? foundry = null) : ISdkProjectsGateway
{
    private const string Log = ".kiota.log";

    public Task<SdkFiles> GeneratedAsync(SdkProject project, SdkContract contract, CancellationToken cancellationToken) =>
        GeneratedAsync(generate, project, contract, pinned.Generator().Version, cancellationToken);

    /// <summary>The same by this Kiota, that of the repository a regeneration runs in.</summary>
    internal static async Task<SdkFiles> GeneratedAsync(
        Func<ApiClientPlanViewModel, string, CancellationToken, Task> generate, SdkProject project, SdkContract contract, GeneratorVersion kiota, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(contract);
        var repository = Directory.CreateTempSubdirectory("foundry-sdk-");
        try
        {
            var plan = new ApiClientPlanViewModel(contract.Api, contract.Content, project.Language.Value, project.ClassName, project.Namespace,
                project.Generated, kiota.Value)
            {
                ContractFile = project.Contract,
            };
            await generate(plan, repository.FullName, cancellationToken).ConfigureAwait(false);
            var files = new List<SdkFile>();
            foreach (var file in Directory.EnumerateFiles(Path.Combine(repository.FullName, project.Generated), "*", SearchOption.AllDirectories)
                .Where(file => Path.GetFileName(file) != Log)
                .Order(StringComparer.Ordinal))
            {
                var path = Path.GetRelativePath(repository.FullName, file).Replace('\\', '/');
                var text = await File.ReadAllTextAsync(file, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                files.Add(new SdkFile(path, text));
            }

            return new SdkFiles(files);
        }
        finally
        {
            repository.Delete(recursive: true);
        }
    }

    public SdkFiles CreatedOnce(SdkProject project, SdkContract contract, Forge forge) =>
        SdkTemplate.CreatedOnce(new SdkTemplate(project, contract, pinned, foundry ?? SdkRegenerationSettings.Of(null)), forge);
}
