using System.Globalization;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>What Azure DevOps answered: its status and its JSON body (empty when none).</summary>
internal sealed record AzureDevOpsAnswer(int Status, JsonTree Body)
{
    private const int SignIn = 203;

    /// <summary>Whether Azure DevOps accepted the exchange: 2xx, except 203, its sign-in page for a token it no longer accepts.</summary>
    public bool Succeeded() => Status is >= 200 and < 300 and not SignIn;

    public bool Is(int expected) => Status == expected;

    /// <summary>
    /// Whether Azure DevOps refused the token or its identity (401, 403), or answered its sign-in page (203) for a token
    /// expired or revoked.
    /// </summary>
    public bool Forbidden() => Status is 403 || TokenRefused();

    /// <summary>
    /// Whether Azure DevOps refused the token (401), or answered its sign-in page (203); on a first exchange, the token itself
    /// is at fault, on a later one a scope it lacks.
    /// </summary>
    public bool TokenRefused() => Status is 401 or SignIn;

    /// <summary>Whether Azure DevOps answers that there is nothing to read here for this identity: refused (401, 403), or not found (400, 404).</summary>
    public bool Unreadable() => Forbidden() || Status is 400 or 404;

    /// <summary>Whether this is a refusal carrying this Azure DevOps error code (TF401028).</summary>
    public bool RefusedWith(string code) =>
        Status is >= 400 and < 500 && Body.Path("message").AsText().StartsWith(code, StringComparison.Ordinal);

    /// <summary>The body of a successful answer; any other is <see cref="AzureDevOpsUnreachableException"/>.</summary>
    public JsonTree SucceededBody() =>
        Succeeded() ? Body : throw new AzureDevOpsUnreachableException("Azure DevOps answered " + Status.ToString(CultureInfo.InvariantCulture));
}
