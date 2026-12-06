namespace Foundry.Api.Shared;

/// <summary>The web page's labels in one language: its tag and the <c>ui.*</c> keys.</summary>
internal sealed record UiMessages(string Language, IReadOnlyDictionary<string, string> Messages);
