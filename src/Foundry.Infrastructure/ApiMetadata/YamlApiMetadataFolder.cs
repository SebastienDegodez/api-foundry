using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;

namespace Foundry.Infrastructure.ApiMetadata;

/// <summary>
/// Reads the folder the API's examples are written to (#626 AC-07): the dispatcher each of its APIMetadata files fixes for
/// an operation of the API (same <c>metadata.name</c> and <c>version</c>), with the file's name.
/// With an examples file the run is merged into, also the examples the APIExamples files of the folder deliver, that file
/// whatever its extension, in the order the merge reads them. A folder that does not exist holds nothing; a file that is no readable YAML, or another kind, fixes nothing.
/// </summary>
internal sealed class YamlApiMetadataFolder(string directory) : IApiMetadataFolderGateway
{
    private static readonly string[] Extensions = [".yaml", ".yml"];

    /// <summary>The API's examples file the run is merged into; none when the run writes its own.</summary>
    internal string? MergedInto { get; init; }

    public async ValueTask<ApiMetadataFolder> ReadAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(directory))
        {
            return new ApiMetadataFolder([]);
        }

        var files = Directory.GetFiles(directory).Order(StringComparer.Ordinal).ToList();
        var fixedDispatchers = new List<FixedDispatcher>();
        var inPlace = new List<ExampleInPlace>();
        foreach (var file in files.Where(file => file == MergedInto || Extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)))
        {
            var text = await File.ReadAllTextAsync(file, cancellationToken);
            fixedDispatchers.AddRange(Fixed(api, Path.GetFileName(file), text));
            inPlace.AddRange(MergedInto is null ? [] : ExamplesInPlaceYaml.Of(api, text));
        }

        return new ApiMetadataFolder(fixedDispatchers) { InPlace = inPlace };
    }

    private static IEnumerable<FixedDispatcher> Fixed(ApiIdentity api, string name, string text) =>
        ApiMetadataYaml.Documents(text)
            .Where(document => ApiMetadataYaml.Names(document, api))
            .SelectMany(ApiMetadataYaml.FixedOperations)
            .Select(operation => new FixedDispatcher(operation, name));
}
