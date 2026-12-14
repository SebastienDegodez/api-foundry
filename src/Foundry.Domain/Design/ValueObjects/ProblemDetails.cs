namespace Foundry.Domain.Design;

/// <summary>
/// The RFC 9457 Problem Details body of an error example whose response the contract leaves without a schema of its own
/// (#625): <c>type</c> <c>about:blank</c>, <c>title</c> the reason phrase of its status, <c>status</c> the status as a
/// number, <c>instance</c> the path of the request, and <c>detail</c> deduced from them, <c>&lt;title&gt; : &lt;instance&gt;</c>.
/// No member is invented: each one is deduced from the contract and the request alone, to review.
/// </summary>
internal sealed record ProblemDetails(string Status, string Instance)
{
    private const string AboutBlank = "about:blank";

    /// <summary>The Problem Details of an error of that status at that path; none for a status that names no error.</summary>
    internal static ProblemDetails? Of(string status, string instance) =>
        ReasonPhrases.Of(status) is null ? null : new ProblemDetails(status, instance);

    /// <summary>Its members, in the order of RFC 9457.</summary>
    internal OrderedDictionary<string, ExampleValue> Members()
    {
        var title = ReasonPhrases.Of(Status)!;
        return new OrderedDictionary<string, ExampleValue>
        {
            ["type"] = ExampleValue.OfText(AboutBlank),
            ["title"] = ExampleValue.OfText(title),
            ["status"] = new ExampleValue(Status),
            ["detail"] = ExampleValue.OfText(title + " : " + Instance),
            ["instance"] = ExampleValue.OfText(Instance),
        };
    }

    /// <summary>Its members as one JSON object.</summary>
    internal ExampleValue Body() =>
        new("{" + string.Join(",", Members().Select(member => JsonMembers.Quoted(member.Key) + ":" + member.Value.Json)) + "}");
}
