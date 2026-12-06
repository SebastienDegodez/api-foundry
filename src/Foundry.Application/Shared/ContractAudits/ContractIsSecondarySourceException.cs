namespace Foundry.Application.Shared.ContractAudits;

/// <summary>Refusal: the contract is the secondary copy of an API whose primary source is another; names the primary.</summary>
public sealed class ContractIsSecondarySourceException(string contract, string primary) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ContractIsSecondarySource";

    public string Contract { get; } = contract;

    /// <summary>The key of the primary contract.</summary>
    public string Primary { get; } = primary;
}
