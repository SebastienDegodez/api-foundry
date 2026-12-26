using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IMockServedContracts"/>: reads the contract as a YAML tree within the reading limits of the other
/// readers (a JSON contract is YAML too), puts one server, the address of the mock, at its root, removes the
/// <c>servers</c> of its paths and operations, which would win over it, and the print of the examples of a mock
/// (<see cref="YamlPartnerMockContracts"/>), without which the lock of a client stays the same when only an example changes, and
/// writes the tree again as YAML. Nothing else is changed in meaning; comments and layout are not kept, Kiota reads the meaning only. A text it cannot read is refused with
/// <see cref="CatalogueContractUnavailableException"/>.
/// </summary>
internal sealed class YamlMockServedContracts : IMockServedContracts
{
    private static readonly YamlScalarNode Servers = new("servers");

    private static readonly YamlScalarNode ExamplesPrint = new(YamlPartnerMockContracts.ExamplesPrint);

    private static readonly EmitterSettings Settings = EmitterSettings.Default.WithBestWidth(int.MaxValue);

    public string PointedAt(string content, MockAddress mock)
    {
        ArgumentNullException.ThrowIfNull(mock);
        var stream = Read(content);
        var root = (YamlMappingNode)stream.Documents[0].RootNode;
        // A contract written in JSON would be written again as « { openapi: … », which Kiota takes for JSON, cannot read, and
        // generates nothing from.
        root.Style = MappingStyle.Block;
        foreach (var item in Mappings(Member(root, "paths")))
        {
            item.Children.Remove(Servers);
            Mappings(item).ToList().ForEach(operation => operation.Children.Remove(Servers));
        }
        (Member(root, "info") as YamlMappingNode)?.Children.Remove(ExamplesPrint);
        root.Children[Servers] = new YamlSequenceNode(new YamlMappingNode { { new YamlScalarNode("url"), JsonAsYaml.Text(mock.Value) } });
        using var writer = new StringWriter();
        stream.Save(new Emitter(writer, Settings), false);
        return writer.ToString();
    }

    private static YamlStream Read(string content)
    {
        if (!ContractGuard.IsWithinLimits(content))
        {
            throw new CatalogueContractUnavailableException();
        }
        try
        {
            var stream = BoundedYamlStream.Create();
            stream.Load(new StringReader(content));
            return stream.Documents is [{ RootNode: YamlMappingNode }] ? stream : throw new CatalogueContractUnavailableException();
        }
        catch (Exception unreadable) when (unreadable is YamlException or ArgumentException or InvalidOperationException)
        {
            throw new CatalogueContractUnavailableException(unreadable);
        }
    }

    private static IEnumerable<YamlMappingNode> Mappings(YamlNode? node) =>
        node is YamlMappingNode mapping ? mapping.Children.Values.OfType<YamlMappingNode>() : [];

    private static YamlNode? Member(YamlMappingNode node, string name) =>
        node.Children.TryGetValue(new YamlScalarNode(name), out var value) ? value : null;
}
