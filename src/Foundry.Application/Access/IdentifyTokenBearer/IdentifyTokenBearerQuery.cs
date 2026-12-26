using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Query: who calls with the personal token of this fingerprint (A6.1).</summary>
public sealed record IdentifyTokenBearerQuery(TokenFingerprint Fingerprint);
