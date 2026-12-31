namespace Foundry.Domain.Design;

/// <summary>
/// The technique of declared error responses (E1.2) and of the negative examples they receive (E1.17). Every error
/// response the operation declares that a request of the contract tells apart from the nominal one gets an example: the
/// validation error response one negative (<c>constraint-negative</c>) per required query parameter the nominal request
/// sends, left out, then per constraint of the request body, then per required header left out (#965); the 404 one <c>declared-error</c> example whose path
/// parameters take a value absent from the contract; the 401 of a secured operation, or its 403 when it declares no 401,
/// the request without its credential. Any other error response gets no example, which no mock could reach (#626): the
/// design reports it with the reason. No example is designed for a status the operation does not declare: an operation
/// without error response is reported by a notice. Pure and deterministic.
/// </summary>
public sealed record DeclaredErrorDesigner : IExampleTechnique
{
    public ExampleLabel Label => ExampleLabel.Of(Technique.DeclaredError);

    public ExampleDesign Design(ContractOperation operation, ValueResolution resolution) =>
        operation.ErrorDesign(resolution).Plus(new ExampleDesign(new ExampleSet([]), [], [.. new[] { operation.Notice() }.OfType<DesignNotice>()]));
}
