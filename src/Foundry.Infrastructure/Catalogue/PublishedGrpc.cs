using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The contract of a gRPC service Contract governance publishes, translated field by field into the catalogue's own records.</summary>
internal static class PublishedGrpc
{
    internal static CatalogueGrpc Of(ContractGrpc described) =>
        new(true, [.. described.Methods.Select(Method)], [.. described.Messages.Select(Message)], [.. described.Enumerations.Select(Enumeration)])
        {
            Description = described.Words.Description,
            Deprecated = described.Words.Deprecated,
            Imports = Some(described.Imports),
            MissingFiles = Some(described.MissingFiles),
        };

    private static CatalogueGrpcMethod Method(DescribedGrpcMethod method) => new(method.Name, method.Sent.Type, method.Received.Type)
    {
        SentInStream = method.Sent.Streamed,
        ReceivedInStream = method.Received.Streamed,
        Description = method.Words.Description,
        Deprecated = method.Words.Deprecated,
    };

    private static CatalogueGrpcMessage Message(DescribedGrpcMessage message) => new(message.Name, [.. message.Fields.Select(Field)])
    {
        Reserved = Some(message.Reserved),
        Description = message.Words.Description,
        Deprecated = message.Words.Deprecated,
    };

    private static CatalogueGrpcField Field(DescribedGrpcField field) => new(field.Name, field.Number, field.Type, Label(field.Label))
    {
        Of = field.Of,
        Description = field.Words.Description,
        Deprecated = field.Words.Deprecated,
    };

    private static CatalogueGrpcEnumeration Enumeration(DescribedGrpcEnumeration enumeration) => new(enumeration.Name, [.. enumeration.Values.Select(Value)])
    {
        Description = enumeration.Words.Description,
        Deprecated = enumeration.Words.Deprecated,
    };

    private static CatalogueGrpcValue Value(DescribedGrpcValue value) => new(value.Name, value.Number) { Description = value.Words.Description, Deprecated = value.Words.Deprecated };

    private static IReadOnlyList<string>? Some(IReadOnlyList<string> names) => names.Count == 0 ? null : names;

    private static string Label(DescribedGrpcLabel label) => label switch
    {
        DescribedGrpcLabel.Singular => "singular",
        DescribedGrpcLabel.Optional => "optional",
        DescribedGrpcLabel.Required => "required",
        DescribedGrpcLabel.Repeated => "repeated",
        DescribedGrpcLabel.Map => "map",
        DescribedGrpcLabel.OneOf => "oneOf",
        _ => throw new ArgumentOutOfRangeException(nameof(label)),
    };
}
