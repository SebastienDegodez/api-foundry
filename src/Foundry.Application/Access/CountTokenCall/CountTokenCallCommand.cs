using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: this call was made with this personal token, which Foundry just recognised (NFR-A04). The entry point names the call.</summary>
public sealed record CountTokenCallCommand(Guid Call, TokenFingerprint Token);
