using Foundry.Application.Design.Published;
using Foundry.Application.ImportedApis;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ImportedApis;

namespace Foundry.UnitTest.ImportedApis;

/// <summary>The APIs of Microcks a person generates examples for, by their protocol: a gRPC service is in none of them yet, whatever is asked.</summary>
public sealed class ListedProtocolsTest
{
    [Theory]
    [InlineData(ImportedApiKinds.Rest, "imported")]
    [InlineData(ImportedApiKinds.Events, "Events")]
    [InlineData(ImportedApiKinds.GraphQl, "GraphQl")]
    [InlineData(ImportedApiKinds.Rest | ImportedApiKinds.Events, "Rest,Events")]
    [InlineData(ImportedApiKinds.Rest | ImportedApiKinds.Events | ImportedApiKinds.GraphQl, "Rest,Events,GraphQl")]
    public async Task Each_kind_asked_lists_its_APIs_and_never_a_gRPC_service(ImportedApiKinds kinds, string listed)
    {
        var apis = await new DesignImportedApiOwnerships(new OneOfEach()).ImportedAsync(kinds, TestContext.Current.CancellationToken);

        Assert.Equal(listed, string.Join(',', apis.Select(api => api.Api.Name.Value)));
    }

    /// <summary>An API of each protocol, named after it.</summary>
    private sealed class OneOfEach : IDesignOwnedApis
    {
        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ImportedAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<PublishedOwnedApi>>([Api("imported", PublishedApiProtocol.Rest)]);

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ServedAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<PublishedOwnedApi>>([.. Enum.GetValues<PublishedApiProtocol>().Select(protocol => Api(protocol.ToString(), protocol))]);

        public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();

        private static PublishedOwnedApi Api(string name, PublishedApiProtocol protocol) => new(ApiIdentity.Of(name, "1.0.0"), ApiOwner.Common(), [], protocol, null, []);
    }
}
