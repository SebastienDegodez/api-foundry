using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What a call carries beyond its request and response that a comparison with its contract reads (E2.9): the trace id
/// of its span, none for a HAR call, and the names of its response headers, never their values.
/// </summary>
public sealed record CallTrail(string? Trace, ValueList<string> Headers);
