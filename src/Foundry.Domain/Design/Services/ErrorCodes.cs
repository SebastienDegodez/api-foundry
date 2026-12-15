namespace Foundry.Domain.Design;

/// <summary>
/// The code an error response's status names, as its reason phrase in upper snake case (<see cref="ReasonPhrases"/>):
/// <c>404</c> is <c>NOT_FOUND</c>. None for a status that names no error.
/// </summary>
internal static class ErrorCodes
{
    internal static string? Of(string status) => ReasonPhrases.Of(status)?.ToUpperInvariant().Replace(' ', '_');
}
