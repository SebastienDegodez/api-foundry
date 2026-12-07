namespace Foundry.Domain.Traffic;

/// <summary>
/// Where an exchange was read (E2.4, E2.17): a span a Collector exported, or a call of a HAR file a person of the team
/// imported, already kept to the hosts of the team's contracts.
/// </summary>
public enum ExchangeSource
{
    Collector,
    Recording,
}
