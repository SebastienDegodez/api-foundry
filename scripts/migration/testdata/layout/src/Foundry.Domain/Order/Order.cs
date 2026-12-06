namespace Foundry.Domain.Order;
public sealed class Order
{
    private Order() { }
    public static Order Place() => new();
}
