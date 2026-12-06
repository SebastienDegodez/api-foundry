using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>Refusal: no contract file at that location (E1.1).</summary>
public sealed class RepositoryContractNotFoundException(ContractLocation location) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryContractNotFound";

    public ContractLocation Location { get; } = location;
}
