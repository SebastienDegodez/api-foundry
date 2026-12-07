using System.Text.RegularExpressions;

using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// One response an operation declares (E1.9): its status as written (<c>201</c>, <c>4XX</c>, <c>default</c>) and what it
/// says of its body.
/// </summary>
public sealed partial record DeclaredResponse
{
    /// <summary>The reason given when a response has no status.</summary>
    public const string NeedsStatus = "response-needs-status";

    public DeclaredResponse(string status, ResponseBody body)
    {
        Status = string.IsNullOrWhiteSpace(status) ? throw new ArgumentException(NeedsStatus, nameof(status)) : status;
        Body = body;
    }

    public string Status { get; }

    public ResponseBody Body { get; }

    /// <summary>Whether it answers this status (<c>403</c>): written as is, or as its range (<c>4XX</c>, <c>4xx</c>).</summary>
    public bool Answers(string answered) => Status == answered || string.Equals(Status, answered[0] + "XX", StringComparison.OrdinalIgnoreCase);

    /// <summary>A client error: <c>4XX</c>, or <c>400</c> to <c>499</c>; never <c>default</c>.</summary>
    public bool IsClientError() => ClientError().IsMatch(Status);

    [GeneratedRegex("^4(XX|xx|[0-9]{2})\\z")]
    private static partial Regex ClientError();
}
