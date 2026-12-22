using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The partner companies of the platform (FR-603, Q4): those its settings seed (<paramref name="seeded"/>) and those an
/// administrator declared, which <paramref name="declared"/> keeps. A company seeded wins over a declaration of the same slug
/// or of the same issuer, made before the setting was: one slug, one issuer, one company. Those read a moment ago are kept a
/// second, a failure too, one reading at a time serving all those who wait for it, a hundred at most, and forgotten at the next
/// declaration.
/// </summary>
internal sealed class KnownPartnerCompanies(IReadOnlyList<PartnerDeclaration> seeded, IPartnerCompanyJournalGateway declared, TimeProvider clock)
    : IPartnerCompanyJournalGateway, IRecentPartnerCompaniesGateway, IDisposable
{
    private const int MostWaiting = 100;

    private static readonly TimeSpan Recent = TimeSpan.FromSeconds(1);

    private readonly SemaphoreSlim one = new(1, 1);
    private int waiting;
    private volatile Reading? last;

    /// <summary>When a company was last declared here: a reading that began before does not know it.</summary>
    private long declaredAt;

    public async Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken) =>
        PartnerCompanies.Of([.. seeded, .. (await declared.ReadAsync(cancellationToken)).Where(IsNotSeeded)]);

    public async Task<PartnerCompanies> ReadRecentAsync(CancellationToken cancellationToken)
    {
        var asked = clock.GetTimestamp();
        try
        {
            return await (RecentTo(asked) ?? WaitThenReadAsync(asked, cancellationToken));
        }
        catch (Exception failure) when (failure is not PartnerCompaniesUnavailableException && !cancellationToken.IsCancellationRequested)
        {
            throw new PartnerCompaniesUnavailableException(failure);
        }
    }

    public async Task RecordAsync(PartnerDeclarationId id, PartnerDeclaration declaration, CancellationToken cancellationToken)
    {
        await declared.RecordAsync(id, declaration, cancellationToken);
        Volatile.Write(ref declaredAt, clock.GetTimestamp());
    }

    public void Dispose() => one.Dispose();

    /// <summary>The last reading, when it began a moment ago, or after this instant however long it lasted; none otherwise.</summary>
    private Task<PartnerCompanies>? RecentTo(long asked) =>
        last is { } reading && reading.Began > Volatile.Read(ref declaredAt) && (reading.Began >= asked || clock.GetElapsedTime(reading.Began) < Recent)
            ? reading.Companies
            : null;

    /// <summary>Waits for its turn, then takes what was read meanwhile, or reads; past a hundred who wait, the next one is told to come back.</summary>
    private async Task<PartnerCompanies> WaitThenReadAsync(long asked, CancellationToken cancellationToken)
    {
        try
        {
            if (Interlocked.Increment(ref waiting) > MostWaiting)
            {
                throw new PartnerCompaniesUnavailableException();
            }

            await one.WaitAsync(cancellationToken);
            try
            {
                return await (RecentTo(asked) ?? ReadThenKeepAsync(cancellationToken));
            }
            finally
            {
                one.Release();
            }
        }
        finally
        {
            Interlocked.Decrement(ref waiting);
        }
    }

    /// <summary>Reads, and keeps what was read or the failure; one its caller left tells nothing, the next one who waits reads again.</summary>
    private async Task<PartnerCompanies> ReadThenKeepAsync(CancellationToken cancellationToken)
    {
        var began = clock.GetTimestamp();
        var reading = ReadAsync(cancellationToken);
        try
        {
            return await reading;
        }
        finally
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                last = new Reading(began, reading);
            }
        }
    }

    private bool IsNotSeeded(PartnerDeclaration kept) =>
        seeded.All(company => company.Declared.Id != kept.Declared.Id && company.Declared.Issuer != kept.Declared.Issuer);

    /// <summary>A reading that ended, and when it began.</summary>
    private sealed record Reading(long Began, Task<PartnerCompanies> Companies);
}
