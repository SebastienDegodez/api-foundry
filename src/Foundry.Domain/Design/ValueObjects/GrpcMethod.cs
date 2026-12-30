using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A method examples are designed for: the message it takes is the body of a request, the one it gives the body of the response, so the
/// techniques run on it as on a REST operation. <paramref name="Sent"/> tells what protobuf sends of a message: not its values by default, which the
/// dispatcher of the mock then never reads.
/// </summary>
public sealed record GrpcMethod(ContractOperation Operation, Func<ExampleValue, ExampleValue> Sent) : IGrpcMethod
{
    public OperationKey Key => Operation.Operation;

    public IEnumerable<string> FieldNames() => Operation.Specification.FieldNames();

    /// <summary>
    /// What the techniques design for the method, but the examples whose answer Microcks would evaluate instead of giving it, reported. A
    /// <c>.proto</c> file declares no error answer: that no invalid value is sent is no gap of the contract.
    /// </summary>
    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques)
    {
        var designed = techniques(Operation);
        var examples = designed.Examples.Stream().ToLookup(IsEvaluated);
        return new ExampleDesign(
            new ExampleSet([.. examples[false]]),
            [.. designed.Gaps().Where(gap => gap.Reason() != GapReason.NoErrorResponse), .. examples[true].Select(Left)],
            []);
    }

    /// <summary>
    /// The examples as the dispatcher of the mock reads their requests. The others are told apart from the first, whatever its technique: a review may
    /// leave the method without its nominal one.
    /// </summary>
    internal OperationExamples OnTheWire(OperationExamples examples) => new(examples.Operation, [.. examples.Examples.Select(OnTheWire)]);

    private Example OnTheWire(Example example) =>
        new(new ExampleHeading(example.Key(), ExampleLabel.Of(Technique.Nominal)), new TracedExchange(example.Exchange() with { Request = example.Request() with { Body = example.Request().Body is { } body ? Sent(body) : null } }, example.Values()));

    private static bool IsEvaluated(Example example) => GraphQlAnswering.IsEvaluated(example.Response().Payload!.Body!.Json);

    private CoverageGap Left(Example example) => new(Key, string.Empty, example.Label(), GapReason.AnswerReadByMicrocks);
}
