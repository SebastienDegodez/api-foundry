using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Which names an observed call gives may be listed (§11 Données): plain, from 1 to <see cref="ObservedName.Longest"/>
/// characters of letters, digits, <c>_</c>, <c>-</c>, <c>.</c> and <c>$</c>.
/// </summary>
public sealed class ObservedNameTests
{
    [Theory]
    [InlineData("q", true)]
    [InlineData("order_id", true)]
    [InlineData("order-id", true)]
    [InlineData("order.id", true)]
    [InlineData("$ref", true)]
    [InlineData("customer_customer_customer_customer_customer_customer_customer_x", true)]
    [InlineData("customer_customer_customer_customer_customer_customer_customer_xy", false)]
    [InlineData("", false)]
    [InlineData("a/b", false)]
    [InlineData("a b", false)]
    public void APlainNameOfOneTo64CharactersIsListable(string name, bool listable) =>
        Assert.Equal(listable, ObservedName.Listable(name));
}
