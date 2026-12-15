namespace Foundry.Application.Design.Published;

/// <summary>
/// Refusal of a decision, a test proposal or a contract update on a divergence the team space does not see now (E2.10,
/// §11 Isolation): another team's API answers the same, as a divergence that no longer shows. Names what was asked; its
/// message is the reason code.
/// </summary>
public sealed class DivergenceNotFoundException(string divergence) : Exception(Reason)
{
    public const string Reason = "DivergenceNotFound";

    public string Divergence { get; } = divergence;
}
