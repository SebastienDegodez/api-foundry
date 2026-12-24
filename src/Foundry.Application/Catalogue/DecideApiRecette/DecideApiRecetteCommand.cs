using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: the owner team of an API declares or changes the address of its recette (FR-502), as it is typed, or withdraws it
/// when <paramref name="Address"/> is none; the person by the name of their identity, their teams read by the use case, under
/// an identifier the entry point gives.
/// </summary>
public sealed record DecideApiRecetteCommand(RecetteDecisionId Id, ApiName Api, string? Address, string Person);
