using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The traffic counts of an API told to whoever reads or keeps them (FR-102, FR-103): each thing counted with its calls,
/// instead of a list of them. Names and numbers only, never a value.
/// </summary>
/// <remarks>Kept in Domain, as <c>IProposedContractRecording</c>: Domain cannot reference Application.</remarks>
public interface ITrafficCountsRecording
{
    /// <summary>The calls of an operation.</summary>
    void Operation(OperationKey operation, CallCount calls);

    /// <summary>The calls of the operation a declared body field appears in.</summary>
    void Field(OperationKey operation, BodyFieldPlace field, CallCount calls);

    /// <summary>The calls of a divergence of the operation.</summary>
    void Divergence(OperationKey operation, DivergenceKey divergence, CallCount calls);

    /// <summary>The calls of the operation a named service made (FR-303).</summary>
    void Caller(OperationKey operation, CallerName caller, CallCount calls);
}
