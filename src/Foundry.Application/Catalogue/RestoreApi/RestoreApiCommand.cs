using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: an administrator of the instance restores an API deleted from the catalogue (A2.9), as they typed its name;
/// <paramref name="Told"/>, the slugs of the partner companies they read that will read it again, none the first time.
/// </summary>
public sealed record RestoreApiCommand(ApiDeletionDecisionId Id, string? Api, IReadOnlyCollection<string> Told, string Person);
