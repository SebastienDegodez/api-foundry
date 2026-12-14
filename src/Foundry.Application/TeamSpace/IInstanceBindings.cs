using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Port: every binding of repositories to team spaces on the instance, as the administrator set them.</summary>
public interface IInstanceBindings
{
    RepositoryOwners Owners();
}
