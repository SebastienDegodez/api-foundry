namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the mock of the API did not answer the trial (FR-105, EP-001-S08): the page shows « mock injoignable » and no
/// answer, since Foundry makes none up.
/// </summary>
public sealed class MockUnreachableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MockUnreachable";
}
