using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: the owner team of an API chooses who may read it (A5.2): everyone, the company or the team; the person by the name
/// of their identity, their teams read by the use case, under an identifier the entry point gives.
/// </summary>
public sealed record ChooseApiVisibilityCommand(VisibilityDecisionId Id, ApiName Api, ApiVisibility Visibility, string Person);
