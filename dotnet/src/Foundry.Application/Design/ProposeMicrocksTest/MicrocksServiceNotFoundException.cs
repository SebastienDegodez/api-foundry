namespace Foundry.Application.Design;

/// <summary>
/// Refusal of a test proposal for an API Microcks does not hold (E2.10): a contract read only in the repository has no
/// Microcks test to run. Names the API.
/// </summary>
public sealed class MicrocksServiceNotFoundException(string api) : Exception(Reason)
{
    public const string Reason = "MicrocksServiceNotFound";

    public string Api { get; } = api;
}
