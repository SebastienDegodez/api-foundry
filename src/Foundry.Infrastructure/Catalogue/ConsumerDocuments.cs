using System.Text.Json;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The services the documents of the operations name (FR-607), read the same from a file as from a row: of each document the names
/// alone are held, and one that does not read is told to the operator (<see cref="UnreadSources"/>).
/// </summary>
internal sealed class ConsumerDocuments(Action<string> tell)
{
    private readonly UnreadSources unread = new(tell);

    /// <summary>The services this document of an API names; none when it does not read.</summary>
    internal IReadOnlyList<string>? ServicesIn(ApiName api, Func<StoredConsumers?> read)
    {
        try
        {
            var services = (read() ?? throw new JsonException("no document")).Services();
            unread.Forget(Source(api));
            return services;
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            return Unread(api, unreadable);
        }
    }

    /// <summary>No service: nothing is kept of this API.</summary>
    internal IReadOnlyList<string> Nothing(ApiName api)
    {
        unread.Forget(Source(api));
        return [];
    }

    internal IReadOnlyList<string>? Unread(ApiName api, Exception reason)
    {
        unread.Tell(Source(api), reason.Message);
        return null;
    }

    /// <summary>The services of all these documents, each once; none when one of them did not read.</summary>
    internal static IReadOnlyList<string>? All(IReadOnlyCollection<IReadOnlyList<string>?> read) =>
        read.Contains(null) ? null : [.. read.SelectMany(services => services!).Distinct(StringComparer.Ordinal)];

    private static string Source(ApiName api) => "the operations kept of " + api.Value;
}
