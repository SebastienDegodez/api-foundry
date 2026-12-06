namespace Foundry.Application.Proposal;

/// <summary>
/// No link is proposed any more, or the patched contract is not the one the person previewed (the traffic, the team's links,
/// the features or the contract changed): nothing is downloaded, the person previews again (E3.7).
/// </summary>
public sealed class ContractLinksOutdatedException : Exception
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public ContractLinksOutdatedException(string contract)
        : base("The links proposed to " + contract + " changed since they were previewed")
    {
        Contract = contract;
    }

    public string Contract { get; }
}
