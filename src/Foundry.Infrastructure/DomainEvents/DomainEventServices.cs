using Foundry.SharedKernel.Events;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.Infrastructure.DomainEvents;

/// <summary>
/// The composition of the domain events: the in-process publisher, scoped so that its handlers resolve in the request's scope.
/// The features that react register their handlers explicitly beside it (no scan, no reflection: Native AOT).
/// </summary>
public static class DomainEventServices
{
    public static IServiceCollection AddFoundryDomainEvents(this IServiceCollection services) =>
        services.AddScoped<IDomainEventPublisher, InProcessDomainEventPublisher>();
}
