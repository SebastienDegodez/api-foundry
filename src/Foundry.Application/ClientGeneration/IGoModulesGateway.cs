using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the Go module of the person's project, as the <c>go.mod</c> at its root names it, read and never written; none without
/// that file, or when it names none.
/// </summary>
public interface IGoModulesGateway
{
    Task<GoModule?> ModuleAsync(CancellationToken cancellationToken);
}
