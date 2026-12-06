using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// An operation of a consolidated document: the method of its calls and the pattern their path takes
/// (<c>GET /orders/{orderId}</c>).
/// </summary>
public sealed record TrafficOperation
{
    public TrafficOperation(string method, PathPattern pattern)
    {
        Method = PlainText.UpperCaseRoot(method);
        Pattern = pattern;
    }

    public string Method { get; }

    public PathPattern Pattern { get; }

    internal string Key() => Method + " " + Pattern.Text();

    /// <summary>Whether OpenAPI names its method.</summary>
    internal bool Described() => Method is "GET" or "PUT" or "POST" or "DELETE" or "OPTIONS" or "HEAD" or "PATCH" or "TRACE";
}
