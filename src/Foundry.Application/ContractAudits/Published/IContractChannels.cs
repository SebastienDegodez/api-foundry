namespace Foundry.Application.ContractAudits.Published;

/// <summary>Published query interface of Contract governance: the channels an AsyncAPI contract text describes. Implemented by ContractChannelsDescriptions.</summary>
public interface IContractChannels
{
    /// <summary>None when the text is not an AsyncAPI 2.x or 3.x document or is beyond the bounds of its description.</summary>
    ContractChannels? Channels(string content);
}
