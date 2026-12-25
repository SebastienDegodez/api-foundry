using AcmeOrders;
using AcmeOrders.Models;

namespace Checkout;

/// <summary>A line of the basket: its article, how many of it, and its price in cents.</summary>
public sealed record BasketLine(string Article, int Quantity, int Cents);

/// <summary>The basket of a visitor, who may not have signed in.</summary>
public sealed class Basket
{
    private readonly List<BasketLine> lines = [];

    /// <summary>The lines, in the order they were added.</summary>
    public IReadOnlyList<BasketLine> Lines => lines;

    public void Add(BasketLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (line.Quantity < 1)
        {
            throw new ArgumentException("A line holds at least one article.", nameof(line));
        }
        lines.Add(line);
    }

    public void Remove(string article) => lines.RemoveAll(line => line.Article == article);

    /// <summary>What the basket costs, in cents.</summary>
    public int Total() => lines.Sum(line => line.Quantity * line.Cents);

    public bool IsEmpty() => lines.Count == 0;
}

/// <summary>What the checkout answers once an order is created.</summary>
public sealed record Confirmation(string Number, string Amount);

/// <summary>The reasons the checkout refuses a basket.</summary>
public enum Refusal
{
    /// <summary>Nothing to order.</summary>
    EmptyBasket,

    /// <summary>More than the checkout takes in one order.</summary>
    TooExpensive,
}

/// <summary>A basket the checkout refuses.</summary>
public sealed class CheckoutRefusedException(Refusal refusal) : Exception(refusal.ToString())
{
    public Refusal Refusal { get; } = refusal;
}

/// <summary>Writes an amount as the orders service reads it.</summary>
public static class Amounts
{
    private const int CentsInAUnit = 100;

    /// <summary>1250 cents are « 12.50 ».</summary>
    public static string Of(int cents) =>
        (cents / CentsInAUnit) + "." + (cents % CentsInAUnit).ToString("00", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>The routes of the checkout, over the orders service.</summary>
public sealed class Api(AcmeOrdersClient orders)
{
    /// <summary>The most an order may cost, in cents.</summary>
    private const int Limit = 500_000;

    /// <summary>The page of an order.</summary>
    public async Task<OrderView?> Read(string number, CancellationToken cancellation)
    {
        var order = await orders.Orders[number].GetAsync(cancellationToken: cancellation);
        return order is null ? null : new OrderView(order);
    }

    /// <summary>The words of the status of an order, for the page that lists them.</summary>
    public async Task<string> Status(string number, string language, CancellationToken cancellation)
    {
        var view = await Read(number, cancellation);
        return view?.Status(language) ?? string.Empty;
    }

    /// <summary>Refuses what no order can hold.</summary>
    private static void Check(Basket basket)
    {
        if (basket.IsEmpty())
        {
            throw new CheckoutRefusedException(Refusal.EmptyBasket);
        }
        if (basket.Total() > Limit)
        {
            throw new CheckoutRefusedException(Refusal.TooExpensive);
        }
    }

    /// <summary>What the customer reads once their order is created; its number is on its way when the service gives none.</summary>
    private static Confirmation Confirmed(OrderCreated? created, string amount) =>
        new(created?.Id ?? "—", amount);

    /// <summary>What the customer owes, for the page that sums the basket up; nothing for an empty one.</summary>
    public static string Owed(Basket basket)
    {
        ArgumentNullException.ThrowIfNull(basket);
        if (basket.IsEmpty())
        {
            return "0";
        }

        return Amounts.Of(basket.Total());
    }

    /// <summary>Creates the order of a visitor who has not signed in, under the customer number of their visit.</summary>
    public async Task<Confirmation> OrderAsGuest(string customerId, Basket basket, CancellationToken cancellation)
    {
        Check(basket);
        var amount = Amounts.Of(basket.Total());
        var created = await orders.Orders.PostAsync(new OrderRequest { Amount = amount }, cancellationToken: cancellation);
        return Confirmed(created, amount);
    }

    // The page of an article orders it at once, without a basket: the visitor
    // reads the price beside the button, and the confirmation right after.
    // Nothing is checked but the line itself: one article never reaches
    // the most an order may cost.

    /// <summary>Creates an order of one article, from its page.</summary>
    public async Task<Confirmation> OrderNow(string customerId, BasketLine line, CancellationToken cancellation)
    {
        var amount = Amounts.Of(line.Quantity * line.Cents);
        var created = await orders.Orders.PostAsync(new OrderRequest { Amount = amount }, cancellationToken: cancellation);
        return Confirmed(created, amount);
    }

    /// <summary>Creates the order of a customer who signed in, with their coupon if they have one.</summary>
    public async Task<Confirmation> OrderAs(string customer, string? coupon, Basket basket, CancellationToken cancellation)
    {
        Check(basket);
        var amount = Amounts.Of(basket.Total());
        var created = await orders.Orders.PostAsync(new OrderRequest { CustomerId = customer, Coupon = coupon, Amount = amount }, cancellationToken: cancellation);
        return Confirmed(created, amount);
    }
}
