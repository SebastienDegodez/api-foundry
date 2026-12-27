using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The SDK repositories the administrators gave to Foundry (EP-007, P4.10), in the order they were given. A repository serves
/// one API in one language only, and an API in a language has one repository only: the same gift made again changes nothing
/// but who gave it and when, at the place of the first one.
/// </summary>
public sealed class SdkRepositories
{
    private readonly IReadOnlyList<SdkRepository> given;

    public SdkRepositories(IEnumerable<SdkRepository> given)
    {
        this.given = [.. given.GroupBy(repository => (repository.Target, repository.Repository.Forge, repository.Repository.Compared)).Select(gifts => gifts.Last())];
    }

    public static SdkRepositories None { get; } = new([]);

    public IReadOnlyList<SdkRepository> All => given;

    /// <summary>Whether every repository given could be read: when not, an API may have one that is not among them.</summary>
    public bool ReadWhole { get; private init; } = true;

    /// <summary>The same repositories, one of those given left unread.</summary>
    public SdkRepositories ReadInPart() => new(given) { ReadWhole = false };

    /// <summary>
    /// The same repositories, the first one changing with the pass: a pass that does not get to all of them is not always
    /// stopped before the same ones.
    /// </summary>
    public IReadOnlyList<SdkRepository> InTurnFor(PassId pass)
    {
        var first = given.Count == 0 ? 0 : pass.Value.ToByteArray()[0] % given.Count;
        return [.. given.Skip(first), .. given.Take(first)];
    }

    /// <summary>The same repositories, but those of the APIs of these names.</summary>
    public SdkRepositories Except(IReadOnlySet<ApiName> apis) => new(given.Where(repository => !apis.Contains(repository.Target.Api))) { ReadWhole = ReadWhole };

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
        if (given.FirstOrDefault(repository => repository.Is(gift.Repository)) is { } holder)
        {
            return holder.Serves(gift.Target) ? false : throw new SdkRepositoryAlreadyGivenException(gift.Repository, holder.Target);
        }

        return given.FirstOrDefault(repository => repository.Serves(gift.Target)) is { } served
            ? throw new SdkTargetAlreadyServedException(gift.Target, served.Repository)
            : true;
    }
}
