using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>Adapter of <see cref="ISdkProjectsGateway"/> (EP-007).</summary>
internal sealed class KiotaSdkProjects(Func<ApiClientPlanViewModel, string, CancellationToken, Task> generate, IPinnedClientGenerator pinned) : ISdkProjectsGateway
{
    public Task<SdkFiles> GeneratedAsync(SdkProject project, ServedClientContract contract, CancellationToken cancellationToken) =>
        throw new NotImplementedException((generate, pinned).ToString());

    public SdkFiles CreatedOnce(SdkProject project, ServedClientContract contract) => throw new NotImplementedException();
}
