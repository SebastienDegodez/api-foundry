namespace Foundry.Api.Shared;

/// <summary>
/// A refused request as JSON, as Java's <c>Refusal</c>: the core's reason, the message in the request's language (kept for
/// the clients that show it as it is) and the parameters of the reason, so that the web page writes the message itself in
/// the language the person chooses afterwards.
/// </summary>
internal sealed record Refusal(string Reason, string Message, IReadOnlyList<string> Parameters);

/// <summary>A refusal and the HTTP status it answers with.</summary>
internal sealed record RefusalAnswer(int Status, Refusal Refusal);
