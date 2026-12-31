using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="GiveSdkRepositoryCommand"/> (EP-007 AC-01 to AC-04, Q1): only an administrator gives a repository
/// (<see cref="IUserAuthorization.RequireAdministrator"/>), for an API with a contract in the catalogue (<see cref="SdkApiUnknownException"/>), a
/// private one included: they give what its team asked of them. The repository is the one its forge names, whatever the way it is
/// written, and is recorded under that name. The repositories already given decide first
/// (<c>SdkRepositories.Admits</c>): one repository serves one API in one language, the same gift made again
/// records nothing, unless the pipeline of the repository was revoked: it is then trusted again, whatever the repository holds by now, with who gave it again and when.
/// A new one is in a language Foundry serves on that forge (<see cref="SdkLanguageNotOnForgeException"/>) and the instance offers (<see cref="ClientLanguageNotOfferedException"/>); those already given stay.
/// Then the forge, as Foundry's application: refused when the application is not installed on the repository
/// (<see cref="SdkRepositoryNotReachableException"/>), when it lacks a right the initialisation needs, each one named
/// (<c>ForgeRights.RequireSdkRights</c>), when the repository holds more than a README, a LICENSE and a <c>.gitignore</c>
/// (<c>RepositoryRoot.RequireOnlyStarterFiles</c>). Nothing is recorded on a refusal; the gift is recorded
/// with who made it and when. Foundry never creates a repository.
/// </summary>
public sealed class GiveSdkRepositoryUseCase(IUserAuthorization authorization, ISdkRepositoryForgesGateway forges, ISdkRepositoryWriterGateway repositories, ISdkGiftSources sources, TimeProvider clock)
{
    public async Task HandleAsync(GiveSdkRepositoryCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        command.Repository.RequireLanguageOnForge();
        if (!await sources.HasContractAsync(command.Repository.Target.Api, cancellationToken))
        {
            throw new SdkApiUnknownException(command.Repository.Target.Api);
        }

        var written = command.Repository.Repository;
        var named = await forges.NameOfAsync(written, cancellationToken) ?? throw new SdkRepositoryNotReachableException(written);
        var gift = new SdkRepository(command.Repository.Target, named).GivenBy(new SdkGift(command.Person, clock.GetUtcNow()));
        var kept = await repositories.ReadAsync(cancellationToken);
        if (!kept.Admits(gift))
        {
            await RestoreAsync(command.Id, kept.Serving(gift.Target)!, gift, cancellationToken);
            return;
        }

        sources.Offered().Require(gift.Target.Language);
        var rights = await forges.RightsOnAsync(gift.Repository, cancellationToken) ?? throw new SdkRepositoryNotReachableException(gift.Repository);
        rights.RequireSdkRights();
        (await forges.RootOfAsync(gift.Repository, cancellationToken)).RequireOnlyStarterFiles();
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await repositories.RecordAsync(command.Id, gift, budget.Token);
    }

    /// <summary>The repository already kept, given again: its pipeline is trusted again from this gift on when it was revoked; else nothing changes.</summary>
    private async Task RestoreAsync(SdkRepositoryId id, SdkRepository kept, SdkRepository again, CancellationToken cancellationToken)
    {
        if (await sources.IsRevokedAsync(kept, cancellationToken))
        {
            using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
            await repositories.GiveAgainAsync(id, again, budget.Token);
        }
    }
}
