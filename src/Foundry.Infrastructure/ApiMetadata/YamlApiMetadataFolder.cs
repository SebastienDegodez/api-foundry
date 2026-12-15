using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ApiMetadata;

/// <summary>
/// Reads the folder the API's examples are written to (#626 AC-07): the dispatcher each of its APIMetadata files fixes for
/// an operation of the API (same <c>metadata.name</c> and <c>version</c>), with the file's name.
/// A folder that does not exist holds nothing; a file that is no readable YAML, or another kind, fixes nothing.
/// </summary>
internal sealed class YamlApiMetadataFolder(string directory) : IApiMetadataFolderGateway
{
    private static readonly string[] Extensions = [".yaml", ".yml"];

    public async ValueTask<ApiMetadataFolder> ReadAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(directory))
        {
            return new ApiMetadataFolder([]);
        }

        var files = Directory.GetFiles(directory).Order(StringComparer.Ordinal).ToList();
        var fixedDispatchers = new List<FixedDispatcher>();
        foreach (var file in files.Where(file => Extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)))
        {
            fixedDispatchers.AddRange(Fixed(api, Path.GetFileName(file), await File.ReadAllTextAsync(file, cancellationToken)));
        }

        return new ApiMetadataFolder(fixedDispatchers);
    }

    private static IEnumerable<FixedDispatcher> Fixed(ApiIdentity api, string name, string text) =>
        ApiMetadataYaml.Documents(text)
            .Where(document => ApiMetadataYaml.Names(document, api))
            .SelectMany(ApiMetadataYaml.FixedOperations)
            .Select(operation => new FixedDispatcher(operation, name));
}
