using System.Text.Json.Nodes;
using Foundry.Domain.ClientGeneration;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The proof of Kiota in a language (EP-004-S03, FR-404), the job « Kiota proof » of the CI, which runs each language beside the
/// others (trait <c>Proves=python</c>): the Kiota Foundry pins generates, with the options of <c>foundry client generate</c>, the
/// complete client of the one reference contract order-api-1.3, aimed at its Microcks mock; a small program over it is built, in
/// .NET published in Native AOT without warning, and calls the mock with each of the 12 verified examples of
/// tests/Resources/reference/kiota-proof, each answer received as the example says, every error in the exception Kiota
/// generated for its status. A changed answer fails the proof naming the contract, the operation and the example. On success,
/// with <c>KIOTA_PROOF_RECORD</c> set, the proof writes its record there, which the job keeps on the branch memory for the image
/// to embed (Q3): the « SDK » tab gives the command of Python and of Java only with it (EP-004-S20, EP-004-S22). Its own
/// Microcks: the shared one serves other examples of Order API 1.3. Run apart from the other tests (trait <c>Category=KiotaProof</c>).
/// </summary>
public abstract class KiotaProofTests<TProof>(TProof proof) : IClassFixture<TProof>
    where TProof : KiotaProof
{
    [Fact]
    public void The_pinned_Kiota_calls_the_12_verified_examples_of_order_api_1_3_on_its_mock_each_answer_as_the_example_says()
    {
        Assert.True(proof.Called.ExitCode == 0, proof.Called.Output);

        var failures = ProofVerdict.Failures(KiotaProof.Contract, KiotaProof.Operation, proof.Examples, proof.Answers);

        Assert.Equal(12, proof.Examples.Count);
        Assert.Empty(failures);
        Assert.Contains(proof.Answers, answer => answer.Example == "email-mal-forme" && answer.Exception == "Problem");
        proof.Record();
    }

    [Fact]
    public void A_changed_answer_fails_the_proof_naming_the_contract_the_operation_and_the_example()
    {
        var altered = proof.Examples.Select(example => example.Name == "email-mal-forme"
            ? example with { Body = JsonNode.Parse("""{"title": "Invalid order", "status": 400}""")! }
            : example).ToList();

        var failures = ProofVerdict.Failures(KiotaProof.Contract, KiotaProof.Operation, altered, proof.Answers);

        var failure = Assert.Single(failures);
        Assert.StartsWith("order-api-1.3 · POST /orders · email-mal-forme: expected 400 ", failure, StringComparison.Ordinal);
    }
}

[Trait("Category", "KiotaProof"), Trait("Proves", "csharp")]
public sealed class CSharpKiotaProofTests(CSharpKiotaProof proof) : KiotaProofTests<CSharpKiotaProof>(proof);

[Trait("Category", "KiotaProof"), Trait("Proves", "python"), Collection(PythonProofs.Name)]
public sealed class PythonKiotaProofTests(PythonKiotaProof proof) : KiotaProofTests<PythonKiotaProof>(proof);

[Trait("Category", "KiotaProof"), Trait("Proves", "java"), Collection(JavaProofs.Name)]
public sealed class JavaKiotaProofTests(JavaKiotaProof proof) : KiotaProofTests<JavaKiotaProof>(proof);

/// <summary>The proofs in Python, one after the other in one container: its packages are downloaded once.</summary>
[CollectionDefinition(Name)]
public sealed class PythonProofs : ICollectionFixture<PythonConsumer>
{
    public const string Name = "The proofs of Kiota in Python";
}

/// <summary>The proofs in Java, one after the other in one container: its packages are downloaded once.</summary>
[CollectionDefinition(Name)]
public sealed class JavaProofs : ICollectionFixture<JavaConsumer>
{
    public const string Name = "The proofs of Kiota in Java";
}
