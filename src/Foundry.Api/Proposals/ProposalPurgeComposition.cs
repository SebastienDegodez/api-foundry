using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Api.Proposals;

/// <summary>
/// Composition root of the retention of proposals (EP-008-S06 AC-03, EP-015, PRD §11 Données, H3): the use case over the
/// registered proposal store (the one that keeps the proposals, whichever it is) and the team folders' settings, run by
/// <see cref="ExpiredProposalsPurge"/> every <c>foundry.proposals.purge-interval</c>
/// (<c>FOUNDRY_PROPOSALS_PURGE_INTERVAL</c>): ISO-8601 (<c>PT10M</c>, the default) or <c>hh:mm:ss</c>; zero or negative, as
/// <c>PT0S</c>, switches the purge off.
/// </summary>
internal static class ProposalPurgeComposition
{
    public const string Setting = "foundry.proposals.purge-interval";

    public static IServiceCollection AddFoundryProposalPurge(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        // Stryker disable once String : the message of a start that fails on a wiring mistake, read by the operator in the log, never by a client
        services.TryAddSingleton<IKeptProposalsGateway>(provider => provider.GetRequiredService<IProposalRepository>() as IKeptProposalsGateway
            ?? throw new InvalidOperationException("The registered proposal store does not keep proposals beyond the request (IKeptProposalsGateway)"));
        services.TryAddSingleton<IProposalRetentionLog, LoggedProposalRetention>();
        services.TryAddSingleton(provider => new ForgetExpiredProposalsUseCase(
            provider.GetRequiredService<IProposalRetention>(), provider.GetRequiredService<IKeptProposalsGateway>(),
            provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<IProposalRetentionLog>()));
        // Read here, before the host is built: an interval out of range stops the start before any service runs.
        var interval = IntervalOf(configuration);
        services.AddHostedService(provider =>
        {
            // Resolved once, here, when the purge is on: a missing gateway stops the start, not the first round.
            Func<PassId, CancellationToken, Task> round = interval > TimeSpan.Zero
                ? RoundOf(provider.GetRequiredService<ForgetExpiredProposalsUseCase>())
                : (_, _) => Task.CompletedTask;
            return new ExpiredProposalsPurge(round, interval, provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<ExpiredProposalsPurge>>());
        });
        return services;
    }

    private static Func<PassId, CancellationToken, Task> RoundOf(ForgetExpiredProposalsUseCase forget) =>
        (pass, stopping) => forget.HandleAsync(new ForgetExpiredProposalsCommand(pass), stopping);

    /// <summary>The longest wait a <see cref="PeriodicTimer"/> takes, in milliseconds.</summary>
    private const long MostMilliseconds = uint.MaxValue - 1L;

    /// <summary>The interval between two rounds of the purge, as <see cref="IntervalOf(IConfiguration, string)"/> reads it.</summary>
    internal static TimeSpan IntervalOf(IConfiguration configuration) => IntervalOf(configuration, Setting);

    /// <summary>
    /// The interval between two rounds of a periodic service, the <paramref name="setting"/>: <paramref name="standard"/> unless set, read as
    /// any Foundry duration (<see cref="FoundryDurations"/>). Zero or negative switches the service off; above zero it is from
    /// 1 ms to the longest wait of a <see cref="PeriodicTimer"/>, else the start is refused.
    /// </summary>
    internal static TimeSpan IntervalOf(IConfiguration configuration, string setting, string standard = "PT10M")
    {
        var text = FoundrySettings.Text(configuration, setting) is { Length: > 0 } value ? value : standard;
        var interval = Read(text, setting);
        if (interval <= TimeSpan.Zero)
        {
            return interval;
        }

        // Stryker disable once String : the message of a start refused on its setting, kept for the operator who reads the log, never sent to a client
        return interval >= TimeSpan.FromMilliseconds(1) && interval.TotalMilliseconds <= MostMilliseconds
            ? interval
            : throw new InvalidOperationException($"{setting} must be zero (off) or from 1 ms to {MostMilliseconds} ms, not '{Printable.Of(text)}'");
    }

    private static TimeSpan Read(string text, string setting)
    {
        try
        {
            return FoundryDurations.Parse(text);
        }
        catch (Exception unreadable) when (unreadable is FormatException or OverflowException or ArgumentException)
        {
            // Stryker disable once String : the message of a start refused on its setting, kept for the operator who reads the log, never sent to a client
            throw new InvalidOperationException($"{setting} is not a duration: '{Printable.Of(text)}' (10m, 600, 500ms, PT10M)", unreadable);
        }
    }
}
