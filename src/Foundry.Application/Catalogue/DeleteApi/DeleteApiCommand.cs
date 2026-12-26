using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: an administrator of the instance deletes an API from the catalogue of Foundry (A2.9), as they typed its name;
/// <paramref name="Told"/>, the slugs of the partner companies they read that lose it, none the first time.
/// </summary>
public sealed record DeleteApiCommand(ApiDeletionDecisionId Id, string? Api, IReadOnlyCollection<string> Told, string Person);
