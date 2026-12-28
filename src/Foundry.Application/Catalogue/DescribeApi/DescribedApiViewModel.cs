using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The operations of the version in force of an API a call takes, by group (P5.4), each group where the contract first names it.</summary>
public sealed record DescribedApiViewModel(ApiVersion Version, IReadOnlyList<DescribedGroupViewModel> Groups);

/// <summary>A group of operations and the name of its sheet; its own name is none for those the contract puts in no group.</summary>
public sealed record DescribedGroupViewModel(AgentSheetName Sheet, string? Name, IReadOnlyList<NamedOperationViewModel> Operations);

/// <summary>An operation, by the name a call gives it, and what it takes and gives.</summary>
public sealed record NamedOperationViewModel(OperationId Operation, DescribedOperationViewModel Described);
