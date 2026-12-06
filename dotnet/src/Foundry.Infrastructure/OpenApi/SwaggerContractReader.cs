using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Shared.Yaml;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// Reads an OpenAPI 3.x document as swagger-parser does and translates it into the design's own contract model
/// (Anti-Corruption Layer). The root field decides first: only <c>openapi: 3.x</c> passes; AsyncAPI, Swagger 2.0 and any other
/// document are refused with <see cref="ContractNotSupportedException"/> (E1.11), so is a document with a <c>$ref</c> that
/// leaves it (<see cref="LocalOpenApi"/>), one swagger-parser cannot read, and one without <c>info</c> (where Java's reader
/// fails on a <c>NullPointerException</c>). No library resolves the references: the tree is walked here, which keeps the
/// adapter free of reflection (Native AOT) and of any loader. Port of the Java <c>SwaggerContractReader</c>.
/// </summary>
public sealed class SwaggerContractReader : IContractReaderGateway
{
    public RestContract Read(ContractDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (!IsOpenApi3(document.Content))
        {
            throw new ContractNotSupportedException(document.Name);
        }

        var tree = LocalOpenApi.Tree(document.Content);
        if (tree is null || LocalOpenApi.Refusal(tree) is not null)
        {
            throw new ContractNotSupportedException(document.Name);
        }

        // Fail closed: a document the port cannot read in every detail is refused, never read half-way and never an unexpected
        // exception of the host (swagger-parser itself answers a document it cannot make sense of with no contract).
        SwDocument read;
        List<ContractOperation> operations;
#pragma warning disable CA1031 // Any failure of reading hostile input is a refusal of the document.
        ReadingLimits.Begin();
        try
        {
            read = SwaggerDeserializer.Read(tree);
            new SwaggerResolver(read).ResolveAll();
            operations = read.HasInfo ? Operations(read) : [];
        }
        catch (Exception)
        {
            throw new ContractNotSupportedException(document.Name);
        }
#pragma warning restore CA1031

        return read.HasInfo
            ? new RestContract(
                ApiIdentity.Of(read.Title!, read.Version ?? "null"),
                new ContractPaths(new ContractOperations(operations), new UnresolvedReferences([])))
            : throw new ContractNotSupportedException(document.Name);
    }

    /// <summary>Jackson's YAML reader says the root field <c>openapi</c> starts with <c>3.</c>.</summary>
    private static bool IsOpenApi3(string content)
    {
        try
        {
            var root = JacksonYaml.ReadTree(System.Text.Encoding.UTF8.GetBytes(content));
            return root.Kind != JacksonNodeKind.Missing && root.Path("openapi").AsText(string.Empty).StartsWith("3.", StringComparison.Ordinal);
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static List<ContractOperation> Operations(SwDocument document) =>
    [
        .. (document.Paths ?? []).SelectMany(path => path.Value.Operations.Select(operation => new ContractOperation(
            new OperationKey(operation.Key + " " + path.Key),
            new OperationSpecification(
                OpenApiSchemas.Request(path.Value.Parameters, operation.Value.Parameters, operation.Value.Body),
                OpenApiSchemas.Responses(operation.Value.Responses))))),
    ];
}
