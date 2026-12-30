using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>Builders of the outlines the rule tests read.</summary>
internal static class ContractFixtures
{
    public static readonly Site PostOrders = Site.Operation(new OperationKey("POST /orders"));

    public static ContractOutline Outline(
        IEnumerable<OperationOutline> operations,
        IEnumerable<ContractMark> marks,
        IEnumerable<Reference> references,
        IEnumerable<PropertyName> names,
        params PropertyName[] taken) =>
        new(
            ApiIdentity.Of("Claims API", "0.9"),
            new OutlineBody(
                new OperationOutlines([.. operations]),
                new OutlineFacts(new ContractTerms(new ContractReferences(references, []), new PropertyNames([.. names], [.. taken])), new ContractMarks([.. marks]))));

    public static ContractOutline Empty(string name, string version) =>
        new(ApiIdentity.Of(name, version), new OutlineBody(new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([]))));

    /// <summary>A contract of two operations that declare no error.</summary>
    public static ContractOutline WithoutError(ApiIdentity api) =>
        new(api, new OutlineBody(
            new OperationOutlines([Operation(PostOrders, 3, [], "201"), Operation(Site.Operation(new OperationKey("PUT /orders")), 9, [], "200")]),
            new ContractTerms(new ContractReferences([], []), new PropertyNames([]))));

    public static OperationOutline Operation(Site site, int line, IEnumerable<OperationTrait> traits, params string[] statuses) =>
        new(
            Location.Of(site, line),
            new OperationDeclaration(
                new DeclaredResponses([.. statuses.Select(status => new DeclaredResponse(status, ResponseBody.None))]),
                new OperationTraits(traits)));

    public static ContractMark Mark(MarkKind kind, Site site, int line) => new(kind, Location.Of(site, line));

    public static PropertyName Name(string spelling, Site site, int line) => new(spelling, Location.Of(site, line));
}
