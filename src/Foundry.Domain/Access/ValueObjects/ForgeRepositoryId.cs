namespace Foundry.Domain.Access;

/// <summary>
/// What a forge knows a repository by, whatever its name (EP-007): its identifier, which a fork or a repository created again under the same name does
/// not share, and that of the account that holds it, which a transfer changes.
/// </summary>
public sealed record ForgeRepositoryId(string Value, string Account);
