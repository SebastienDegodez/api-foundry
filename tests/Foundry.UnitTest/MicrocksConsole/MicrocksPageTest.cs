using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.MicrocksConsole;

/// <summary>The address of an operation in the console of Microcks: each part the contract writes is escaped, and none may be missing.</summary>
public sealed class MicrocksPageTest
{
    private static readonly Uri Console = new("https://microcks.acme.internal/");
    private static readonly OperationKey Refunds = new("POST /refunds");

    [Fact]
    public void Each_part_of_the_address_is_escaped() => Assert.Equal(
        "https://microcks.acme.internal/#/services/Acme%20Pay%20%26%20Co%20%232:2.3%2B1?operation=POST%20%2Frefunds&exchange=a%26b",
        MicrocksPage.Of(Console, ApiIdentity.Of("Acme Pay & Co #2", "2.3+1"), Refunds).Showing("a&b").Value);

    [Fact]
    public void No_part_of_the_address_may_be_missing()
    {
        var api = ApiIdentity.Of("acme-payments", "2.3.0");
        Assert.Throws<ArgumentNullException>("microcks", () => MicrocksPage.Of(null!, api, Refunds));
        Assert.Throws<ArgumentNullException>("api", () => MicrocksPage.Of(Console, null!, Refunds));
        Assert.Throws<ArgumentNullException>("operation", () => MicrocksPage.Of(Console, api, null!));
    }
}
