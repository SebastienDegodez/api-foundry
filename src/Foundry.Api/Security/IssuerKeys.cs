using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Foundry.Api.Security;

/// <summary>
/// The keys an issuer publishes, read when a token needs them (EP-007, Q3). Anyone may send a token that names a key of their own:
/// a reading is therefore shared by the requests that come while it lasts, and none starts before <see cref="AfterAnswer"/> since
/// the last one, or <see cref="AfterFailure"/> when it failed. Any other request is answered at once by what is known: the keys of
/// the last answer, or its failure. A key the issuer withdrew is no longer accepted once its keys are read again, at the latest
/// after <see cref="Lasting"/>; an issuer that does not answer then keeps the ones known.
/// </summary>
internal sealed class IssuerKeys(Func<Task<OpenIdConnectConfiguration>> read, TimeProvider clock) : IConfigurationManager<OpenIdConnectConfiguration>
{
    internal static readonly TimeSpan AfterAnswer = TimeSpan.FromMinutes(1);
    internal static readonly TimeSpan AfterFailure = TimeSpan.FromSeconds(10);
    internal static readonly TimeSpan Lasting = TimeSpan.FromHours(12);

    private readonly Lock gate = new();
    private Task reading = Task.CompletedTask;
    private OpenIdConnectConfiguration? known;
    private Exception? failure;
    private DateTimeOffset readAt;
    private DateTimeOffset answeredAt;

    /// <summary>What is known of the issuer, read first when nothing is.</summary>
    public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel) => KnowingAsync(null, cancel);

    /// <summary>Asked by the scheme for a key it does not find: <see cref="KnowingAsync"/> already looked for it.</summary>
    public void RequestRefresh()
    {
    }

    /// <summary>
    /// What is known of the issuer, read again when the key of this identifier is not in it and a reading may start. Without the
    /// key, or without anything known, a last reading that failed is thrown: whether the token is good cannot be told.
    /// </summary>
    public async Task<OpenIdConnectConfiguration> KnowingAsync(string? key, CancellationToken cancellationToken)
    {
        await ReadingFor(key).WaitAsync(cancellationToken).ConfigureAwait(false);
        lock (gate)
        {
            return known is not null && (failure is null || Holds(key)) ? known : throw new InvalidOperationException("The keys of the issuer cannot be read", failure);
        }
    }

    /// <summary>The reading this request waits for: none when what is known is enough, one in progress, or a new one when enough time went by.</summary>
    private Task ReadingFor(string? key)
    {
        lock (gate)
        {
            var now = clock.GetUtcNow();
            if (Holds(key) && now < answeredAt + Lasting)
            {
                return Task.CompletedTask;
            }

            if (reading.IsCompleted && now >= readAt + (failure is null ? AfterAnswer : AfterFailure))
            {
                reading = ReadAsync();
            }

            return reading;
        }
    }

    /// <summary>Whether something is known, with the key of this identifier when one is named.</summary>
    private bool Holds(string? key) => known is not null && (key is null || known.SigningKeys.Any(held => held.KeyId == key));

    private async Task ReadAsync()
    {
        OpenIdConnectConfiguration? answer = null;
        Exception? unread = null;
        try
        {
            // Not under the gate of the request that starts it, nor within its time: others wait for this reading too, which bounds its own.
            await Task.Yield();
            answer = await read().ConfigureAwait(false);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            unread = failed;
        }

        lock (gate)
        {
            (known, failure, readAt) = (answer ?? known, unread, clock.GetUtcNow());
            answeredAt = answer is null ? answeredAt : readAt;
        }
    }
}
