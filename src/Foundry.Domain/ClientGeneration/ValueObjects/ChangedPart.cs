using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>Where a change sits in its operation, as the portal places it: its part (<c>request</c> or the response status) and its location (<c>body</c>, <c>status</c>).</summary>
public sealed record ChangedPart(string Part, ValueList<string> Location)
{
    private const string Request = "request";

    /// <summary>Whether it sits in what the consumer sends.</summary>
    public bool IsInRequest() => Part == Request;
}
