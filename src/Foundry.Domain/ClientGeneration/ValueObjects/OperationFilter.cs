namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// A filter of Kiota, a pattern of the paths it generates (FR-401, EP-004-S04): an operation alone, its path then its method
/// (<c>/payments/{paymentId}/refunds#POST</c>), or a pattern a lock keeps (<c>/payments/**</c>). It is passed to Kiota as the
/// value of an option, so it is never blank and never starts as an option (<c>-</c>) or a response file (<c>@</c>) would.
/// </summary>
public sealed record OperationFilter
{
    public OperationFilter(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        if (string.IsNullOrWhiteSpace(pattern) || pattern[0] is '-' or '@')
        {
            // Stryker disable once String: the text of an exception
            throw new ArgumentException("A filter of Kiota is a pattern of paths, not an option: " + pattern, nameof(pattern));
        }
        Pattern = pattern;
    }

    /// <summary>The pattern as Kiota reads it: <c>/payments/{paymentId}/refunds#POST</c>.</summary>
    public string Pattern { get; }
}
