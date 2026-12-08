namespace Foundry.Domain.Design;

/// <summary>
/// What a call answered that a link is deduced from (E3.4): its <c>Location</c> header and its response body, as
/// observed, an absent body read as empty.
/// </summary>
public sealed record LocatedAnswer(string Location, string Body);
