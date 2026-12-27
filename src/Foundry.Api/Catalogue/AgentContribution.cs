using Foundry.Application.ContractScores;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// What Foundry and Microcks add to an API, for an agent that reads the score of its contract in the same call: one that cannot be
/// read is logged and never hides the score.
/// </summary>
internal sealed partial class AgentContribution(ReadContributionUseCase read, ILogger<AgentContribution> logger)
{
    public async Task<ContributionViewModel?> OfAsync(ApiName api, CancellationToken cancellationToken)
    {
        try
        {
            return await read.HandleAsync(new ReadContributionQuery(api), cancellationToken);
        }
        catch (Exception unread) when (unread is not (NotAnInternalUserException or OperationCanceledException or OutOfMemoryException))
        {
            LogNotRead(logger, unread);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "What Foundry and Microcks add to an API could not be read: an agent reads the score of its contract alone")]
    private static partial void LogNotRead(ILogger logger, Exception unread);
}
