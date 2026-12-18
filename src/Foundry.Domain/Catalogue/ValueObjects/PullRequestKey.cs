using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Which pull request proposes a version (FR-301): its repository and its number on that repository.</summary>
public sealed record PullRequestKey(RepositoryName Repository, PullRequestNumber Number)
{
    /// <summary>Whether it is a pull request of this repository.</summary>
    internal bool IsOn(RepositoryName repository) => Repository == repository;

    /// <summary>What identifies it: its repository and its number.</summary>
    internal IEnumerable<string> Fingerprint() => [Repository.Value, Number.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)];

    /// <summary>Its order against another pull request: by repository, then by number.</summary>
    internal int CompareWith(PullRequestKey other)
    {
        var repository = string.CompareOrdinal(RepositoryText(), other.RepositoryText());
        return repository != 0 ? repository : Number.CompareWith(other.Number);
    }

    private string RepositoryText() => Repository.Value;
}
