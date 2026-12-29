using Foundry.Application.Shared;
using Foundry.Domain.Design;

namespace Foundry.Application.ImportedApis;

/// <summary>
/// Lists every REST API Microcks has imported, each with its owner and labels, since every team reads every API (API
/// ownership rule) but those private to another one (A5.3), left out without a word, or refuses with <see cref="ImportedApisUnavailableException"/> when it does not answer (E1.1).
/// </summary>
public sealed class ListImportedApisUseCase(IImportedApiOwnerships ownership, IUnlistedApis unlisted, IUserAuthorization user)
{
    public async ValueTask<ImportedApisViewModel> ListAsync(CancellationToken cancellationToken)
    {
        var imported = await ownership.ImportedAsync(cancellationToken);
        var teams = user.TeamSpaces();
        var hidden = new HiddenApis(await unlisted.HiddenFromAsync(teams, cancellationToken));
        return new(imported.Where(owned => !hidden.Hide(owned.Api.Name, owned.Owner, teams)));
    }
}
