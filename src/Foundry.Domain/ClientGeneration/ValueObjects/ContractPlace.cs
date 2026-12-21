namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The place of the contract a lock of Kiota gives, <c>descriptionLocation</c>, as Kiota wrote it (FR-405, EP-004-S04 Q4):
/// <c>../AcmePayments-2.3.0.openapi.yaml</c> when Foundry handed the contract to Kiota (<see cref="ContractFile"/>).
/// </summary>
public sealed record ContractPlace
{
    public ContractPlace(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value;
    }

    public string Value { get; }
}
