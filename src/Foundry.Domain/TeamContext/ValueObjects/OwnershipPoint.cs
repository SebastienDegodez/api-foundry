using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Where the owner of an API stood at some moment: how many decisions could have given it one, and the repositories it was imported from,
/// since an API imported from elsewhere later keeps the owner it had through these.
/// </summary>
public sealed record OwnershipPoint(OwnershipDecisionCount Counted, ValueList<RepositoryName> ImportedFrom);
