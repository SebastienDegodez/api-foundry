using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractIdentities"/> (FR-301): what a contract text is, read by <see cref="IContractShapes"/>:
/// the name of its API (<c>info.title</c>), its version, the print of its shape and version (<see cref="ShapePrint"/>,
/// unchanged by a description, an example or a comment), and each operation, by its verb and path and its
/// <c>operationId</c>. An Events contract and a GraphQL schema are identified alike, and by the print of its text when it is beyond the bounds of the shape. None when
/// the text is neither, or is an OpenAPI one beyond these bounds. No entry point:
/// the catalogue's adapter calls it through the interface, the composition root registers it.
/// </summary>
public sealed class ContractIdentities(IContractShapes shapes) : IContractIdentities
{
    public IdentifiedContract? Identify(string content)
    {
        try
        {
            var shape = shapes.Shape(content);
            return Identified(shapes.Names(content), shape.Version.Text, ShapePrint.Of(shape));
        }
        catch (ContractNotReadableException unread)
        {
            return Beyond(content, unread.Reason is ContractNotReadableReason.TooLarge);
        }
    }

    public IReadOnlyList<string> GrpcServices(IReadOnlyList<GrpcContractFile> files) => shapes.GrpcServices(files);

    public string? GrpcProposal(GrpcContractChange change) => shapes.GrpcProposal(change);

    /// <summary>
    /// An Events contract or a GraphQL schema too large to be compared, or the contract of a gRPC service that cannot be read, which its text
    /// names all the same: its name and the print of its text; none for another one.
    /// </summary>
    private IdentifiedContract? Beyond(string content, bool tooLarge)
    {
        try
        {
            return shapes.Names(content) is { } names && (names.OfGrpc || (tooLarge && (names.OfEvents || names.OfGraphQl))) ? Identified(names, names.Version, ShapePrint.OfText(content)) : null;
        }
        catch (ContractNotReadableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private static IdentifiedContract Identified(ContractNames names, string version, ShapePrint print) =>
        new(names.Title, version, print.Digest, names.Operations) { OfEvents = names.OfEvents, OfGraphQl = names.OfGraphQl, OfGrpc = names.OfGrpc };
}
