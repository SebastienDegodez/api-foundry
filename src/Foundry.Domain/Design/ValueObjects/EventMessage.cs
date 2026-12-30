using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A message examples are designed for: its headers and its content are what a request carries for a REST operation, and nothing
/// answers it. The techniques run on it as on that request; what they design is then told as a message: its real operation, its
/// name in front of the example's, its values under <c>eventMessage</c>.
/// </summary>
public sealed record EventMessage(MessageKey Key, RequestSpecification Carried) : IEventMessage
{
    private const string Nothing = "null";

    /// <summary>
    /// What Microcks reads in the content of a message: a template, or an expression on a request nobody made, for which it
    /// sends nothing.
    /// </summary>
    private static readonly string[] Expressions = ["{{", "request.", "response."];

    public IEnumerable<string> FieldNames() => Carried.FieldNames();

    /// <summary>
    /// What the techniques design for the message, but the examples the mock would not send as they are: one without content,
    /// and one whose content Microcks reads as an expression; each is reported.
    /// </summary>
    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques)
    {
        var designed = techniques(new ContractOperation(Key.Drawn(), new OperationSpecification(Carried, ResponseSpecifications.OneWay())));
        var kept = designed.Examples.Stream().Where(example => Unsent(example) is null).Select(Told).ToList();
        var left = designed.Examples.Stream().Select(Left).OfType<CoverageGap>().Distinct();
        return new ExampleDesign(new ExampleSet(kept), [.. designed.Gaps().Select(Told), .. left], []);
    }

    private static GapReason? Unsent(Example example)
    {
        if (example.Request().Body is not { } content || content.Json == Nothing)
        {
            return GapReason.ContentNotDescribed;
        }

        return Expressions.Any(expression => content.Json.Contains(expression, StringComparison.Ordinal)) ? GapReason.ReadByMicrocks : null;
    }

    private CoverageGap? Left(Example example) =>
        Unsent(example) is { } reason ? new CoverageGap(Key.Operation, Key.Field(string.Empty), example.Label(), reason) : null;

    private CoverageGap Told(CoverageGap gap) =>
        new(Key.Operation, Key.Field(gap.Field()), gap.Label(), gap.Reason() == GapReason.NoErrorResponse ? GapReason.InvalidNotSent : gap.Reason());

    private Example Told(Example example) =>
        new(new ExampleKey(Key.Operation, Key.Example(example.Name())), example.Label(), example.Exchange(), example.Values().InMessage());
}
