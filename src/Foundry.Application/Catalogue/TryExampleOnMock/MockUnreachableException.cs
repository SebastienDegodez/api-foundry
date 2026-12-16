namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the mock of the API did not answer the trial (connection refused, unknown host, delay passed, answer beyond the
/// bound read) (FR-105, EP-001-S08); the page shows « mock injoignable » and no answer: Foundry invents none.
/// </summary>
public sealed class MockUnreachableException : Exception
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MockUnreachable";

    public MockUnreachableException()
        : base(Reason)
    {
    }

    public MockUnreachableException(Exception cause)
        : base(Reason, cause)
    {
    }
}
