using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="ISdkProjectsGateway"/> (EP-007): the code of the SDK written by the Kiota the instance runs, through
/// <c>KiotaOnPath</c> as for <c>foundry client generate</c>, with the options of the project (<c>-o src/AcmePayments.Client/Generated
/// -c AcmePaymentsClient -n AcmePayments.Client</c>), in a folder of its own that is removed after; every file Kiota wrote is
/// read back as it wrote it, its log <c>.kiota.log</c> left out, and its lock file <c>kiota-lock.json</c> pointed at the contract
/// of the repository (<c>contract/acme-payments.yaml</c>) instead of the temporary file Kiota read. The files created once come
/// from the model of <see cref="DotnetSdkTemplate"/>.
/// </summary>
internal sealed class KiotaSdkProjects(Func<ApiClientPlanViewModel, string, CancellationToken, Task> generate, IPinnedClientGenerator pinned) : ISdkProjectsGateway
{
    private const string Log = ".kiota.log";
    private const string LockFile = "kiota-lock.json";

    public async Task<SdkFiles> GeneratedAsync(SdkProject project, ServedClientContract contract, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(contract);
        var repository = Directory.CreateTempSubdirectory("foundry-sdk-");
        try
        {
            var plan = new ApiClientPlanViewModel(contract.Api, contract.Content, ClientLanguage.CSharp.Value, project.ClassName, project.Value,
                project.Generated, pinned.Generator().Version.Value);
            await generate(plan, repository.FullName, cancellationToken).ConfigureAwait(false);
            var files = new List<SdkFile>();
            foreach (var file in Directory.EnumerateFiles(Path.Combine(repository.FullName, project.Generated), "*", SearchOption.AllDirectories)
                .Where(file => Path.GetFileName(file) != Log)
                .Order(StringComparer.Ordinal))
            {
                var path = Path.GetRelativePath(repository.FullName, file).Replace('\\', '/');
                var text = await File.ReadAllTextAsync(file, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                files.Add(new SdkFile(path, Path.GetFileName(file) == LockFile ? Locked(text, project, contract) : text));
            }

            return new SdkFiles(files);
        }
        finally
        {
            repository.Delete(recursive: true);
        }
    }

    public SdkFiles CreatedOnce(SdkProject project, ServedClientContract contract) => DotnetSdkTemplate.CreatedOnce(project, contract, pinned);

    /// <summary>The lock file of Kiota, its description the contract of the repository, from the folder of the generated code.</summary>
    private static string Locked(string text, SdkProject project, ServedClientContract contract)
    {
        if (JsonNode.Parse(text) is not JsonObject lockFile)
        {
            return text;
        }

        var depth = project.Generated.Count(character => character == '/') + 1;
        lockFile["descriptionLocation"] = string.Concat(Enumerable.Repeat("../", depth)) + DotnetSdkTemplate.ContractPath(contract);
        return lockFile.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }
}
