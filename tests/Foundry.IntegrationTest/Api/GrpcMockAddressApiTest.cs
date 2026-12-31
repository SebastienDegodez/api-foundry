namespace Foundry.IntegrationTest.Api;

/// <summary>The address of the gRPC mocks (<c>foundry.microcks.grpc-url</c>, FR-105): one no gRPC client can call stops the start of the host, and is not repeated.</summary>
public sealed class GrpcMockAddressApiTest
{
    private const string Setting = "foundry.microcks.grpc-url";

    [Theory]
    [InlineData("mocks.acme.example:9090")]
    [InlineData("https://lea:secret@mocks.acme.example")]
    public void The_host_does_not_start_on_an_address_that_is_none(string address)
    {
        using var host = new AddressHost(address);

        var refusal = Assert.Throws<InvalidOperationException>(() => host.CreateClient());

        Assert.StartsWith(Setting + " ", refusal.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("acme", refusal.Message, StringComparison.Ordinal);
    }

    /// <summary>An Api host with this address alone.</summary>
    private sealed class AddressHost(string address) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string> { [Setting] = address };
    }
}
