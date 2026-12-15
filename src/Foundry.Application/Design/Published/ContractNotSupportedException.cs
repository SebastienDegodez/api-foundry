using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>Refusal: ContractNotSupported.</summary>
public sealed class ContractNotSupportedException(string documentName) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ContractNotSupported";

    public string DocumentName { get; } = documentName;
}
