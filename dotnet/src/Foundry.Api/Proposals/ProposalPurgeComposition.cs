using System.Globalization;
using System.Xml;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Api.Proposals;

/// <summary>
/// Composition root of the retention of proposals (EP-008-S06 AC-03, EP-015, PRD §11 Données, H3), Java's
/// <c>ProposalRetentionWiring</c> and <c>ExpiredProposalsPurge</c>: the use case over the registered proposal store (the
/// one that keeps the proposals, whichever it is) and the team folders' settings, run by <see cref="ExpiredProposalsPurge"/>
/// every <c>foundry.proposals.purge-interval</c> (<c>FOUNDRY_PROPOSALS_PURGE_INTERVAL</c>): ISO-8601 (<c>PT10M</c>, the
/// default) or <c>hh:mm:ss</c>; zero or negative, as <c>PT0S</c>, switches the purge off.
/// </summary>
internal static class ProposalPurgeComposition
{
    public const string Setting = "foundry.proposals.purge-interval";

    public static IServiceCollection AddFoundryProposalPurge(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IKeptProposalsGateway>(provider => provider.GetRequiredService<IProposalRepository>() as IKeptProposalsGateway
            ?? throw new InvalidOperationException("The registered proposal store does not keep proposals beyond the request (IKeptProposalsGateway)"));
        services.TryAddSingleton<IProposalRetentionLog, LoggedProposalRetention>();
        services.TryAddSingleton(provider => new ForgetExpiredProposalsUseCase(
            provider.GetRequiredService<ITeamTrafficSettingsGateway>(), provider.GetRequiredService<IKeptProposalsGateway>(),
            provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<IProposalRetentionLog>()));
        services.AddHostedService(provider => new ExpiredProposalsPurge(
            () => provider.GetRequiredService<ForgetExpiredProposalsUseCase>().Handle(new ForgetExpiredProposalsCommand()),
            IntervalOf(configuration), provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<ExpiredProposalsPurge>>()));
        return services;
    }

    /// <summary>The interval between two rounds: <c>PT10M</c> unless set; a value that is no duration stops the start.</summary>
    internal static TimeSpan IntervalOf(IConfiguration configuration)
    {
        var text = (FoundrySettings.Text(configuration, Setting) is { Length: > 0 } value ? value : "PT10M").Trim();
        return text.StartsWith('P') || text.StartsWith("-P", StringComparison.Ordinal)
            ? XmlConvert.ToTimeSpan(text)
            : TimeSpan.Parse(text, CultureInfo.InvariantCulture);
    }
}
