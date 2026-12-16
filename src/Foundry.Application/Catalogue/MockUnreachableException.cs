namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the mock of the API does not answer the trial (FR-105, EP-001-S08); no answer is invented.</summary>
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
