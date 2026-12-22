namespace Foundry.Application.Catalogue;

/// <summary>Query: the company a person may sign in with at the address of its portal (FR-603), before anyone is signed in; the company as the address names it.</summary>
public sealed record ReadPartnerSignInQuery(string Company);
