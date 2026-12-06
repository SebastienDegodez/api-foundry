namespace Foundry.Domain.Order;
public sealed class Basket : IDiscountPolicy
{
    private readonly List<int> items = [];
}
