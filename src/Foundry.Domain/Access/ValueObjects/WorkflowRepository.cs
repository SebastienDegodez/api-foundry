using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The repository of a run, as its forge signed it (EP-007): its identifier, which decides, and the name it had when the run started, by which the
/// forge is asked about it. Each is empty when the token has none.
/// </summary>
public sealed record WorkflowRepository(string Id, string Name)
{
    /// <summary>The repository of this name on GitHub; none when it is no name of a repository.</summary>
    public RepositoryName? Named()
    {
        try
        {
            return new RepositoryName(Forge.GitHub, Name);
        }
        // Stryker disable once Block : an emptied catch ends the method on the default return Stryker adds, null, as this one does
        catch (RepositoryLocationInvalidException)
        {
            return null;
        }
    }
}
