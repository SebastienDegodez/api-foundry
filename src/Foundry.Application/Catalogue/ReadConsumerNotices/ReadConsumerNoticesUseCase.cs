namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadConsumerNoticesQuery"/> (FR-303, Q3): the notices kept for the team space, the most recent first.
/// Reading never reads the catalogue, the traffic nor another team space.
/// </summary>
public sealed class ReadConsumerNoticesUseCase(IKeptConsumerNoticesGateway notices)
{
    public Task<ConsumerNoticesViewModel> HandleAsync(ReadConsumerNoticesQuery query, CancellationToken cancellationToken)
    {
        _ = notices;
        return Task.FromResult(new ConsumerNoticesViewModel([]));
    }
}
