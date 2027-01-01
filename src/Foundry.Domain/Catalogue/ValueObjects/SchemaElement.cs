using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What stands for an operation in a comparison of two GraphQL schemas or of two versions of a gRPC service, as <c>diff.classifier v1</c>
/// names it, and its name: a <c>query</c>, a <c>mutation</c>, a <c>subscription</c> or a <c>type</c> they use; a <c>method</c>, a
/// <c>message</c> or an <c>enum</c> they use.
/// </summary>
public sealed record SchemaElement(string Kind, string Name)
{
    /// <summary>The element of a GraphQL schema this key names (<c>QUERY film</c>, <c>TYPE Film</c>); none for the operation of another API.</summary>
    public static SchemaElement? OfGraphQl(OperationKey key) => key.Value.Split(' ', 2) switch
    {
        ["QUERY", var name] => new SchemaElement("query", name),
        ["MUTATION", var name] => new SchemaElement("mutation", name),
        ["SUBSCRIPTION", var name] => new SchemaElement("subscription", name),
        ["TYPE", var name] => new SchemaElement("type", name),
        _ => null,
    };

    /// <summary>The element of a gRPC service this key names (<c>METHOD CreateRefund</c>, <c>MESSAGE RefundRequest</c>); none for the operation of another API.</summary>
    public static SchemaElement? OfGrpc(OperationKey key) => key.Value.Split(' ', 2) switch
    {
        ["METHOD", var name] => new SchemaElement("method", name),
        ["MESSAGE", var name] => new SchemaElement("message", name),
        ["ENUM", var name] => new SchemaElement("enum", name),
        _ => null,
    };

    /// <summary>The element this key names, of either; none for the operation of a REST API or the side of a channel.</summary>
    public static SchemaElement? Of(OperationKey key) => OfGraphQl(key) ?? OfGrpc(key);

    /// <summary>Whether this key names a method of a gRPC service.</summary>
    public static bool IsAMethod(OperationKey key) => OfGrpc(key) is { Kind: "method" };

    /// <summary>How a person calls the operation of this key, as they subscribe to it: <c>QUERY film</c>, and <c>CreateRefund</c> for a method.</summary>
    public static string CallOf(string key) => OfGrpc(new OperationKey(key))?.Name ?? key;
}
