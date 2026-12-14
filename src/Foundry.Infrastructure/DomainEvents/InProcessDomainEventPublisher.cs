using Foundry.SharedKernel.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Foundry.Infrastructure.DomainEvents;

/// <summary>
/// The in-process dispatcher of the domain events (AGENTS.md section 6): the handlers registered for the event's type run
/// one after the other, in their registration order, in the calling request. A handler that fails is logged and the next
/// one still runs; the publisher does not throw for it, so the command that published the event is not undone. A cancelled
/// token is no failure: it propagates to the caller.
/// </summary>
internal sealed partial class InProcessDomainEventPublisher(IServiceProvider services, ILogger<InProcessDomainEventPublisher> logger)
    : IDomainEventPublisher
{
    public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : IDomainEvent
    {
        foreach (var handler in services.GetServices<IDomainEventHandler<TEvent>>())
        {
            await HandleAsync(handler, domainEvent, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task HandleAsync<TEvent>(IDomainEventHandler<TEvent> handler, TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : IDomainEvent
    {
        try
        {
            await handler.HandleAsync(domainEvent, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception failure) when (failure is not OperationCanceledException and not OutOfMemoryException)
        {
            LogHandlerFailed(logger, failure, typeof(TEvent).Name, handler.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Domain event {EventName} not fully handled: handler {HandlerName} failed; the command is kept")]
    private static partial void LogHandlerFailed(ILogger logger, Exception failure, string eventName, string handlerName);
}
