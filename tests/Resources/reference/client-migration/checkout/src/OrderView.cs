using AcmeOrders;
using AcmeOrders.Models;

namespace Checkout;

/// <summary>What the page of an order shows of it.</summary>
public sealed class OrderView(Order order)
{
    /// <summary>The number the customer reads on their receipt.</summary>
    public string Number => order.Id ?? "—";

    /// <summary>The amount, as the orders service writes it.</summary>
    public string Amount => order.Amount ?? "0";

    /// <summary>Whether the order left the warehouse.</summary>
    public bool Shipped => order.Status == Order_status.SHIPPED;

    /// <summary>The words of the status, in the language of the page.</summary>
    public string Status(string language) => language == "fr" ? French() : English();

    private string English() => Shipped ? "Shipped" : Waiting() ? "Waiting for payment" : "Paid";

    private string French() => Shipped ? "Expédiée" : Waiting() ? "En attente de paiement" : "Payée";

    /// <summary>
    /// Whether the page offers to pay again. An order that waits for its payment longer than an hour is
    /// cancelled by the orders service, so the button is shown only while the order waits.
    /// </summary>
    public bool OffersToPay() => Waiting() && !Shipped;

    /// <summary>The colour of the badge beside the status.</summary>
    public string Badge() => (Shipped, Waiting()) switch
    {
        (true, _) => "green",
        (_, true) => "orange",
        _ => "blue",
    };

    private bool Waiting()
    {
        // The orders service has no other word for it.
        return order.Status == Order_status.PENDING;
    }
}
