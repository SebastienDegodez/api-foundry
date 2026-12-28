using Foundry.Application.Design.Published;
using Foundry.Infrastructure.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reading Microcks as the person who asks (PRD-access A1.5): the entry point, which holds their session, gives the token. What Foundry
/// keeps for everyone and the rules that decide who may change an API stay read by the service account (<see cref="ContractsWithoutDeleted"/>).
/// </summary>
public static class MicrocksPersonModule
{
    /// <summary>Reads what is shown to a person with the token <paramref name="ofTheCaller"/> gives, none being the service account.</summary>
    public static IServiceCollection AddMicrocksReadAsThePerson(
        this IServiceCollection services, Func<IServiceProvider, CancellationToken, Task<string?>> ofTheCaller)
    {
        services.TryAddSingleton(provider => new PersonMicrocksToken(cancellation => ofTheCaller(provider, cancellation)));
        return services;
    }

    /// <summary>Whether this instance reads Microcks with a token (<c>foundry.microcks.token-url</c>); without one, nobody needs any.</summary>
    public static bool IsReadWithAToken(IConfiguration configuration) => DesignModule.MicrocksAccountOf(configuration).TokenEndpoint is not null;

    /// <summary>
    /// The token of Microcks' realm for the person <paramref name="assertion"/> names (RFC 7523), asked for by the service account's client,
    /// and how long it lives; <see cref="MicrocksAccessRefusedException"/> when that realm refuses it.
    /// </summary>
    public static Task<(string Token, TimeSpan Lifetime)> RedeemAsync(IConfiguration configuration, string assertion, CancellationToken cancellation) =>
        MicrocksTokens.RedeemedAsync(DesignModule.MicrocksAccountOf(configuration), assertion, DesignModule.MicrocksTimeoutOf(configuration), cancellation);
}
