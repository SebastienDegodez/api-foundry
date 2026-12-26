namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: an address did not give the contract. Only the host is told: the rest of an address may hold a secret.
/// </summary>
public sealed class ContractDownloadRefusedException(string host, string reason, int? status, Exception? cause) : Exception(reason, cause)
{
    /// <summary>No answer, or not a whole one in time.</summary>
    public const string Unreachable = "ContractDownload.unreachable";

    /// <summary>An answer that is not a success.</summary>
    public const string Refused = "ContractDownload.refused";

    /// <summary>A redirection to an address where a contract is not read: http on another machine.</summary>
    public const string Redirected = "ContractDownload.redirected";

    /// <summary>A web page, often the one to sign in, answered as a success.</summary>
    public const string WebPage = "ContractDownload.webPage";

    /// <summary>An answer larger than a contract may be.</summary>
    public const string TooLarge = "ContractDownload.tooLarge";

    /// <summary>An answer that is not UTF-8 text.</summary>
    public const string NotText = "ContractDownload.notText";

    /// <summary>The host asked, or the one it redirected to.</summary>
    public string Host { get; } = host;

    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public string Reason { get; } = reason;

    /// <summary>The status of the answer, when it is the reason.</summary>
    public int? Status { get; } = status;
}
