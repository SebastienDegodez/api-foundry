using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.EventChanges;
using Foundry.UnitTest.GraphQlChanges;

namespace Foundry.UnitTest.GrpcChanges;

/// <summary>One pass of the projection over the gRPC services Microcks holds and the pull requests that propose versions of them.</summary>
internal static class ProposedGrpcPass
{
    internal static ProjectCatalogueUseCase Over(ProposedVersionSources sources, HeldServices services, TimeProvider clock) =>
        ProposedEventPass.Over(sources, ProposedGraphQlPass.Shapes(), new HeldEvents(() => null), clock, null, services);

    internal static string Reference(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GrpcChanges", "reference", name + ".proto"));
}

/// <summary>The <c>.proto</c> files Microcks holds of each gRPC service, the file of the service first; none for another one.</summary>
internal sealed class HeldServices : IDesignGrpc
{
    private readonly Dictionary<string, IReadOnlyList<string>> files = [];

    internal void Hold(string service, params string[] protos) => files[service] = protos;

    public ValueTask<PublishedGrpcService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(files.GetValueOrDefault(api.Name.Value) is { } held
            ? new PublishedGrpcService([]) { Proto = held.Count == 0 ? null : held[0], Imported = [.. held.Skip(1)] }
            : null);

    public ValueTask<IReadOnlyList<GrpcMethodMock>?> MocksOfAsync(ApiIdentity api, string? descriptor, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<GrpcMethodMock>?>(null);
}
