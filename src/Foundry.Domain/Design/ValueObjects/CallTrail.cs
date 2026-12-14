using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What a call carries beyond its request and response that a comparison with its contract or its counts read (E2.9,
/// FR-303): where it comes from, the trace id of its span and the service that called it, and the names of its response
/// headers, never their values.
/// </summary>
public sealed record CallTrail(CallOrigin Origin, ValueList<string> Headers)
{
    /// <summary>The trace id of its span, none for a HAR call (E2.9).</summary>
    public string? Trace => Origin.Trace;

    /// <summary>The service that called it, none when nobody was named (FR-303).</summary>
    public CallerName? Caller => Origin.Caller;
}
