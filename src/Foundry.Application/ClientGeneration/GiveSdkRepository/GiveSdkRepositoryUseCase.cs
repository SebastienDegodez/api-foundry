using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="GiveSdkRepositoryCommand"/> (EP-007 AC-01 to AC-04, Q1): only an administrator gives a repository
/// (<see cref="IUserAuthorization.RequireAdministrator"/>). The repository is the one its forge names, whatever the way it is
/// written, and is recorded under that name. The repositories already given decide first
/// (<c>SdkRepositories.Admits</c>): one repository serves one API in one language, the same gift made again records nothing.
/// Then the forge, as Foundry's application: refused when the application is not installed on the repository
/// (<see cref="SdkRepositoryNotReachableException"/>), when it lacks a right the initialisation needs, each one named
/// (<c>ForgeRights.RequireSdkRights</c>), when the repository holds more than a README, a LICENSE and a <c>.gitignore</c>
/// (<c>RepositoryRoot.RequireOnlyStarterFiles</c>). Nothing is recorded on a refusal; the gift is recorded
/// with who made it and when. Foundry never creates a repository.
/// </summary>
public sealed class GiveSdkRepositoryUseCase(IUserAuthorization authorization, ISdkRepositoryForgesGateway forges, ISdkRepositoryWriterGateway repositories, TimeProvider clock)
{
    public async Task HandleAsync(GiveSdkRepositoryCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        authorization.RequireAdministrator();
        var written = command.Repository.Repository;
        var named = await forges.NameOfAsync(written, cancellationToken) ?? throw new SdkRepositoryNotReachableException(written);
        var gift = new SdkRepository(command.Repository.Target, named).GivenBy(new SdkGift(command.Person, clock.GetUtcNow()));
        if (!(await repositories.ReadAsync(cancellationToken)).Admits(gift))
        {
            return;
        }

        var rights = await forges.RightsOnAsync(gift.Repository, cancellationToken) ?? throw new SdkRepositoryNotReachableException(gift.Repository);
        rights.RequireSdkRights();
        (await forges.RootOfAsync(gift.Repository, cancellationToken)).RequireOnlyStarterFiles();
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await repositories.RecordAsync(command.Id, gift, budget.Token);
    }
}
