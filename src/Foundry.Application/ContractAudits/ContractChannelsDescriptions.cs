using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractChannels"/>: the channels an AsyncAPI contract text describes, read by
/// <see cref="IChannelDescriptions"/>; none when the text cannot be read. No entry point: the catalogue's adapter calls it through the
/// interface, the composition root registers it.
/// </summary>
public sealed class ContractChannelsDescriptions(IChannelDescriptions descriptions) : IContractChannels
{
    public ContractChannels? Channels(string content)
    {
        try
        {
            return descriptions.Channels(content);
        }
        catch (ContractNotReadableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
