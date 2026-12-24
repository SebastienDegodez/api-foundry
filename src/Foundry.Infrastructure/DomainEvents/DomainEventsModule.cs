using Foundry.SharedKernel.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.DomainEvents;

/// <summary>
/// The composition of the domain events: the in-process publisher, scoped so that its handlers resolve in the request's scope.
/// The features that react register their handlers explicitly beside it (no scan, no reflection: Native AOT). Registered once, whichever feature
/// asks first.
/// </summary>
public static class DomainEventsModule
{
    public static IServiceCollection AddDomainEventsModule(this IServiceCollection services)
    {
        services.TryAddScoped<IDomainEventPublisher, InProcessDomainEventPublisher>();
        return services;
    }
}
