using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ApiMetadata;

/// <summary>
/// Writes the dispatchers of an API as an APIMetadata <c>v1alpha1</c> file of Microcks (#626): its metadata the contract's
/// name and version, each operation keyed <c>VERB /path</c> with its <c>dispatcher</c> and its <c>dispatcherRules</c> as a
/// literal block, in the order given. A YAML node tree is built and emitted: no reflection serializer, so the writer is
/// Native AOT safe.
/// </summary>
internal sealed class YamlApiMetadataWriter : IApiMetadataWriterGateway
{
    private const string Version = "mocks.microcks.io/v1alpha1";
    private const string Kind = "APIMetadata";

    private static readonly EmitterSettings Settings = EmitterSettings.Default.WithBestWidth(int.MaxValue);

    public ValueTask<string> WriteAsync(ApiIdentity api, IReadOnlyList<OperationDispatcher> dispatchers, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Written(api, dispatchers));

    internal static string Written(ApiIdentity api, IReadOnlyList<OperationDispatcher> dispatchers)
    {
        var operations = new YamlMappingNode();
        foreach (var dispatcher in dispatchers)
        {
            operations.Add(Text(dispatcher.Operation.Value), new YamlMappingNode
            {
                { Text("dispatcher"), Text(dispatcher.Dispatcher.Kind) },
                { Text("dispatcherRules"), new YamlScalarNode(dispatcher.Dispatcher.Rules) { Style = ScalarStyle.Literal } },
            });
        }

        var file = new YamlMappingNode
        {
            { Text("apiVersion"), Text(Version) },
            { Text("kind"), Text(Kind) },
            { Text("metadata"), new YamlMappingNode { { Text("name"), Text(api.Name.Value) }, { Text("version"), Text(api.Version.Value) } } },
            { Text("operations"), operations },
        };
        using var writer = new StringWriter();
        new YamlStream(new YamlDocument(file)).Save(new Emitter(writer, Settings), false);
        return writer.ToString();
    }

    private static YamlScalarNode Text(string text) => JsonAsYaml.Text(text);
}
