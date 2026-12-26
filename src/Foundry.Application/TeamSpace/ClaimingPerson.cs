namespace Foundry.Application.TeamSpace;

/// <summary>Who makes, takes back or answers a claim on an API: a person signed in to the web page. Takes its port as an argument.</summary>
internal static class ClaimingPerson
{
    /// <summary>Their name; refused with <see cref="ClaimNeedsAPersonException"/> to anything else.</summary>
    internal static string Of(IApiClaimSources sources) => sources.Person() ?? throw new ClaimNeedsAPersonException();
}
