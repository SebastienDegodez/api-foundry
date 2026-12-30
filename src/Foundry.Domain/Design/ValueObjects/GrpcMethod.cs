using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A method examples are designed for: the message it takes is the body of a request, the one it gives the body of the response, so the
/// techniques run on it as on a REST operation. Without a dispatcher, the mock chooses its example by the fields of the message only when
/// they are all simple values (<paramref name="IsToldApart"/>); else it may always give the first.
/// </summary>
public sealed record GrpcMethod(ContractOperation Operation, bool IsToldApart) : IGrpcMethod
{
    public OperationKey Key => Operation.Operation;

    public IEnumerable<string> FieldNames() => Operation.Specification.FieldNames();

    /// <summary>
    /// What the techniques design for the method, but the examples whose answer Microcks would evaluate instead of giving it, reported. A
    /// <c>.proto</c> file declares no error answer: that no invalid value is sent is no gap of the contract. The design is
    /// told with a notice when the mock needs a dispatcher to give each of the others.
    /// </summary>
    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques)
    {
        var designed = techniques(Operation);
        var examples = designed.Examples.Stream().ToLookup(IsEvaluated);
        IReadOnlyList<Example> answered = [.. examples[false]];
        return new ExampleDesign(
            new ExampleSet(answered),
            [.. designed.Gaps().Where(gap => gap.Reason() != GapReason.NoErrorResponse), .. examples[true].Select(Left).Distinct()],
            answered.Count > 1 && !IsToldApart ? [new DesignNotice(Key, DesignNoticeReason.MockNeedsDispatcher)] : []);
    }

    private static bool IsEvaluated(Example example) => GraphQlAnswering.IsEvaluated(example.Response().Payload!.Body!.Json);

    private CoverageGap Left(Example example) => new(Key, string.Empty, example.Label(), GapReason.AnswerReadByMicrocks);
}
