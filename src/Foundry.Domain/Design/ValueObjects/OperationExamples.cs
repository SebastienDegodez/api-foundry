using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>An operation of the contract, with the credential it requires if secured, and its generated examples in order (#626).</summary>
public sealed record OperationExamples(ContractOperation Operation, MockedExamples Mocked)
{
    private const string Unauthorized = "401";
    private const string Forbidden = "403";

    public OperationExamples(ContractOperation operation, ValueList<Example> examples)
        : this(operation, new MockedExamples(examples, []))
    {
    }

    /// <summary>The examples the mock holds.</summary>
    public ValueList<Example> Examples => Mocked.Held;

    /// <summary>The negatives the mock must not hold (#965).</summary>
    internal ValueList<Example> LeftOut => Mocked.LeftOut;

    /// <summary>Its first nominal example; none when the generation gave it none.</summary>
    public Example? Nominal() => Examples.FirstOrDefault(example => example.Technique().Text == Technique.Nominal.Text);

    /// <summary>
    /// The example that answers a request without the credential the operation requires: its first 401, else its first 403;
    /// none when the operation is not secured.
    /// </summary>
    public Example? Security() =>
        Operation.Credential() is null
            ? null
            : Examples.FirstOrDefault(example => example.Response().Status == Unauthorized)
                ?? Examples.FirstOrDefault(example => example.Response().Status == Forbidden);

    /// <summary>The request of the example as the mock receives it: with the credential, unless the example answers its absence.</summary>
    public ReplayedRequest Replay(Example example) => new(example, example == Security() ? null : Operation.Credential());
}
