namespace Foundry.Domain.Order;
public sealed class Lines
{
    private readonly IReadOnlyList<OrderLine> lines;
    internal Lines(IReadOnlyList<OrderLine> lines) { this.lines = lines; }
}
