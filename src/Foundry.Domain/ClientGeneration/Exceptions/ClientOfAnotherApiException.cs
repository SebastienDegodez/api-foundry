namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the folder of the client holds that of another API, whose name gives the same package (« Acme Payments » and
/// « acme-payments » both give <c>acme_payments</c>, FR-410): the generation would replace it.
/// </summary>
public sealed class ClientOfAnotherApiException(string folder, ContractPlace contract) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientOfAnotherApi";

    /// <summary>The folder, relative to the root of the repository: <c>src/generated/acme_payments</c>.</summary>
    public string Folder { get; } = folder;

    /// <summary>The contract the lock found there names, which holds the name of the other API.</summary>
    public ContractPlace Contract { get; } = contract;
}
