namespace Foundry.Domain.Order;
public sealed class OrderLine
{
    private int quantity;
    public void Add() { quantity++; }
}
