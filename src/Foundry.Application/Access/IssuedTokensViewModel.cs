namespace Foundry.Application.Access;

/// <summary>The personal tokens an administrator looks after (A6.4), the most recent first.</summary>
public sealed record IssuedTokensViewModel(IReadOnlyList<IssuedTokenViewModel> Tokens);

/// <summary>A personal token and whose it is: their name when it was last read, or their identifier at their provider when it cannot be told.</summary>
public sealed record IssuedTokenViewModel(string Person, PersonalTokenViewModel Token);
