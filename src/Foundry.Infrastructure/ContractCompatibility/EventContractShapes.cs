using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.AsyncApi;
using Foundry.Toolkit.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads the shape of an AsyncAPI 2.x or 3.x contract (anti-corruption layer), in the document its channels are read in
/// (<see cref="EventDocument"/>): its <c>info.version</c> and the facts <c>diff.classifier v1</c> compares (<see cref="EventShapeWalk"/>). No
/// other document is opened. A contract whose shape would hold more facts than one of an OpenAPI contract may, or that repeats its
/// schemas without end, is refused as too large.
/// </summary>
internal sealed class EventContractShapes(long factLimit) : IContractShapes
{
    public EventContractShapes()
        : this(YamlContractShapes.FactLimit)
    {
    }

    /// <summary>The reader of the host, within the fact limit of the OpenAPI contracts.</summary>
    internal static EventContractShapes From(IConfiguration configuration) =>
        new(FoundrySettings.LargeNumber(configuration, YamlContractShapes.FactLimitSetting, YamlContractShapes.FactLimit));

    public ContractShape Shape(string content)
    {
        var document = Read(content);
        return new ContractShape(new ContractVersion(Info(document, "version")), new EventShapeWalk(document, ShapeBudget.OfEvents(content, factLimit)).Facts());
    }

    /// <summary>Its <c>info.title</c>, and each operation by the side of the channel it is on, with the name Microcks gives it.</summary>
    public ContractNames Names(string content)
    {
        var document = Read(content);
        return new ContractNames(Info(document, "title"), [.. new EventOperations(document).All().Select(Identified)]) { OfEvents = true, Version = Info(document, "version") };
    }

    private static IdentifiedOperation Identified(EventOperation operation) => new(EventShapeWalk.SideOf(operation).Operation, operation.Name);

    private static EventDocument Read(string content) =>
        EventDocument.Of(content) ?? throw new ContractNotReadableException(ContractNotReadableReason.NeitherOpenApiNorAsyncApi);

    private static string Info(EventDocument document, string name) => EventDocument.Words(document.Root["info"], name) ?? string.Empty;
}
