using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DownloadedContracts;

/// <summary>The file a contract is downloaded as (P1.3): its name comes from the contract, and names a file and nothing else.</summary>
public sealed class DownloadedContractTest
{
    [Theory]
    [InlineData("acme_payments", "2.3.0", "acme_payments-2.3.0.yaml")]
    [InlineData("Paiements été", "1.0", "Paiements-t-1.0.yaml")]
    [InlineData("../../etc/passwd", "1", "etc-passwd-1.yaml")]
    [InlineData("a\"; filename=\"b.exe", "1", "a-filename-b.exe-1.yaml")]
    [InlineData("a\r\nX-Header: 1", "1", "a-X-Header-1-1.yaml")]
    [InlineData("日本", "語", "contract.yaml")]
    public void Its_name_holds_only_what_a_file_name_can(string api, string version, string name) =>
        Assert.Equal(name, DownloadedContract.Of(ApiIdentity.Of(api, version), "openapi: 3.0.3").Name);

    [Theory]
    [InlineData("\uFEFF{\"openapi\": \"3.0.3\"}")]
    [InlineData(" \t\r\n{\"openapi\": \"3.0.3\"}")]
    public void A_text_that_opens_an_object_is_JSON_and_stays_unchanged(string text)
    {
        var file = DownloadedContract.Of(ApiIdentity.Of("acme-rates", "1.2.0"), text);

        Assert.Equal((true, "acme-rates-1.2.0.json", text), (file.Json, file.Name, file.Text));
    }

    [Fact]
    public void It_needs_an_API_and_a_text()
    {
        Assert.Equal("api", Assert.Throws<ArgumentNullException>(() => DownloadedContract.Of(null!, "openapi: 3.0.3")).ParamName);
        Assert.Equal("text", Assert.Throws<ArgumentNullException>(() => DownloadedContract.Of(ApiIdentity.Of("acme-rates", "1.2.0"), null!)).ParamName);
    }
}
