using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>An imported API and who owns it (API ownership rule, §11 Isolation).</summary>
public sealed record OwnedApi(ApiIdentity Api, ApiOwner Owner, IReadOnlyList<string> Labels);
