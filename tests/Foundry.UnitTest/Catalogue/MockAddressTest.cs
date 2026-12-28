using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The address of the mock of an API (EP-001-S04, FR-105): the Microcks the browser reaches, then <c>/rest/</c>, the name
/// and the version of the API, each a segment of a path as Microcks writes it.
/// </summary>
public sealed class MockAddressTest
{
    [Theory]
    [InlineData("https://microcks.acme.internal", "acme-payments", "2.3.0", "https://microcks.acme.internal/rest/acme-payments/2.3.0")]
    [InlineData("https://microcks.acme.internal/", "acme-payments", "2.3.0", "https://microcks.acme.internal/rest/acme-payments/2.3.0")]
    [InlineData("https://acme.internal/microcks/", "acme-payments", "2.3.0", "https://acme.internal/microcks/rest/acme-payments/2.3.0")]
    [InlineData("http://localhost:8585", "Acme Payments API", "2.3.0 beta", "http://localhost:8585/rest/Acme+Payments+API/2.3.0+beta")]
    [InlineData("https://microcks.acme.internal", "legacy/invoices", "1.0#2", "https://microcks.acme.internal/rest/legacy%2Finvoices/1.0%232")]
    [InlineData("https://microcks.acme.internal", "Orders & Payments", "1.0.0", "https://microcks.acme.internal/rest/Orders+&+Payments/1.0.0")]
    [InlineData("https://microcks.acme.internal", "API (beta)", "1.0.0", "https://microcks.acme.internal/rest/API+(beta)/1.0.0")]
    [InlineData("https://microcks.acme.internal", "l'API", "1.0.0", "https://microcks.acme.internal/rest/l'API/1.0.0")]
    [InlineData("https://microcks.acme.internal", "a!$&'()*,:=@b", "1:2", "https://microcks.acme.internal/rest/a!$&'()*,:=@b/1:2")]
    [InlineData("https://microcks.acme.internal", "a?b;c%26+d", "1.0.0", "https://microcks.acme.internal/rest/a%3Fb%3Bc%2526%2Bd/1.0.0")]
    public void The_address_of_the_mock_is_the_microcks_then_rest_the_name_and_the_version(string microcks, string name, string version, string address)
    {
        Assert.Equal(address, MockAddress.Of(new Uri(microcks), ApiIdentity.Of(name, version)).Value);
    }

    [Fact]
    public void An_address_needs_a_microcks_and_an_api()
    {
        Assert.Throws<ArgumentNullException>(() => MockAddress.Of(null!, ApiIdentity.Of("acme-payments", "2.3.0")));
        Assert.Throws<ArgumentNullException>(() => MockAddress.Of(new Uri("https://microcks.acme.internal"), null!));
    }
}
