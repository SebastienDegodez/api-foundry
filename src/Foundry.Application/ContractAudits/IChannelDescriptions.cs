using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Port of the description of an AsyncAPI contract text: its channels and their messages, read in the text alone, without fetching any
/// reference. Refuses with <see cref="ContractNotReadableException"/> a text that is not an AsyncAPI 2.x or 3.x document, or is beyond its bounds.
/// </summary>
public interface IChannelDescriptions
{
    ContractChannels Channels(string content);
}
