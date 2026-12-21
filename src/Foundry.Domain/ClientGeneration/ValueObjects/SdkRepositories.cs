using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The SDK repositories the administrators gave to Foundry (EP-007, P4.10), in the order they were given. A repository serves
/// one API in one language only, and an API in a language has one repository only: the same gift made again changes nothing.
/// </summary>
public sealed class SdkRepositories
{
    private readonly IReadOnlyList<SdkRepository> given;

    public SdkRepositories(IEnumerable<SdkRepository> given)
    {
        ArgumentNullException.ThrowIfNull(given);
        this.given = [.. given];
    }

    public static SdkRepositories None { get; } = new([]);

    public IReadOnlyList<SdkRepository> All => given;

    /// <summary>The repositories of this API, one per language.</summary>
    public IReadOnlyList<SdkRepository> Of(ApiName api) => [.. given.Where(repository => repository.Target.Api == api)];

    /// <summary>The repository of this API in this language; none before an administrator gives one.</summary>
    public SdkRepository? Serving(SdkTarget target) => given.FirstOrDefault(repository => repository.Serves(target));

    /// <summary>
    /// Whether this gift is new: false when it is already kept as it is. Refused with
    /// <see cref="SdkRepositoryAlreadyGivenException"/> when the repository serves another API or language, and with
    /// <see cref="SdkTargetAlreadyServedException"/> when the API in that language has another repository.
    /// </summary>
    public bool Admits(SdkRepository gift)
    {
        ArgumentNullException.ThrowIfNull(gift);
        if (given.Contains(gift))
        {
            return false;
        }

        if (given.FirstOrDefault(repository => repository.Is(gift.Repository)) is { } holder)
        {
            throw new SdkRepositoryAlreadyGivenException(gift.Repository, holder.Target);
        }

        return given.FirstOrDefault(repository => repository.Serves(gift.Target)) is { } served
            ? throw new SdkTargetAlreadyServedException(gift.Target, served.Repository)
            : true;
    }
}
