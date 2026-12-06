using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Published read model: the scenario references (<c>file#name</c>) and the step patterns of a team space, each with the
/// operation it links to, in file order.
/// </summary>
public sealed record MappedScenarios(ValueList<MappedScenarios.Mapping> References, ValueList<MappedScenarios.Mapping> Patterns)
{
    /// <summary>A source as written and its operation.</summary>
    public sealed record Mapping(string Source, OperationKey Operation);
}
