namespace Foundry.Domain.Design;

/// <summary>
/// The technique of declared error responses (E1.2) and of the negative examples they receive (E1.17). Every error
/// response the operation declares gets an example: the validation error response gets one negative per constraint of
/// the request body (<c>constraint-negative</c>), any other error response one <c>declared-error</c> example whose
/// path parameters take a value absent from the contract. No example is designed for a status the operation does not
/// declare: an operation without error response is reported by a notice. Pure and deterministic.
/// </summary>
public sealed record DeclaredErrorDesigner : IExampleTechnique
{
    public ExampleDesign Design(ContractOperation operation, ValueResolution resolution) =>
        new(new ExampleSet([.. operation.ErrorExamples(resolution)]), [], [.. new[] { operation.Notice() }.OfType<DesignNotice>()]);
}
