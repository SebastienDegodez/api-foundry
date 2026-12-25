using System.Text.Json.Nodes;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The hostile proof of Kiota in a language (EP-004-S09, FR-408, FR-404), run by the job « Kiota proof » of the CI beside the
/// proof on order-api-1.3 (trait <c>Category=KiotaHostileProof</c>, Q1; <c>Proves=python</c> for one language): the Kiota Foundry
/// pins generates, through the code of <c>foundry client generate hostile-api</c>, the client of the hostile contract of
/// tests/Resources/openapi/hostile/codegen (Q3), in a checkout-service repository. Kiota escapes, Foundry never touches the
/// code: the proof reads it. Each description, the sentence to the agent that reads the code included, stays in its comment or
/// its docstring, whatever character ends its line and however it writes the end of the comment; the value
/// « "; Environment.Exit(1); // » of the enumeration and of the default is a string; the client is written in its folder with the
/// names Foundry passes, whatever x-ms-kiota-info imposes, and no file outside changes. Every payload that would run leaves the
/// witness hostile-witness (Q2): it must never exist. A case a faulty Kiota lets through fails the proof naming it. Two controls
/// keep the proof alive: a payload let out of its comment does leave the witness, and the same Kiota without the names Foundry
/// passes does take those of x-ms-kiota-info.
/// </summary>
public abstract class KiotaHostileProofTests<TProof>(TProof proof) : IClassFixture<TProof>
    where TProof : KiotaHostileProof
{
    private protected TProof Proof { get; } = proof;

    private protected HostileCode Reading => Proof.Reading;

    [Fact]
    public void Every_hostile_description_stays_in_its_comment()
    {
        Assert.Null(Proof.Refusal);
        Assert.All(["Note", "Author"], schema => Assert.Equal(DescriptionsOf(Proof.Contract, schema), DescriptionsOf(Proof.Handed, schema)));
        Assert.All("\r\u0085\u2028\u2029", end => Assert.Contains(DescriptionsOf(Proof.Handed, "Note"), description => description.Contains(end, StringComparison.Ordinal)));
        Assert.Empty(HostileVerdict.TextFailures(Reading, Proof.Code));
    }

    [Fact]
    public void The_hostile_value_is_a_string() => Assert.Empty(HostileVerdict.Failures(Reading, Proof.Code, HostileVerdict.Value));

    [Fact]
    public void The_client_is_written_in_its_folder_with_the_names_Foundry_passes_and_no_file_outside_changes()
    {
        Assert.Null(Proof.Refusal);
        Assert.Empty(HostileVerdict.Failures(Reading, Proof.Code, HostileVerdict.Names));
        Assert.Equal(Proof.Before, Proof.After);
    }

    // A contract whose texts Kiota copies no more proves nothing: each case missing is named.
    [Fact]
    public void A_Kiota_that_copies_a_description_no_more_fails_the_proof_naming_the_case()
    {
        var silent = Proof.Code.ToDictionary(file => file.Key, file => file.Value.Replace("WitnessSchema", string.Empty, StringComparison.Ordinal), StringComparer.Ordinal);

        Assert.Equal(["hostile-api · the description of Note: missing from the code (" + Reading.FileOf("Note") + ")"], HostileVerdict.Failures(Reading, silent));
    }

    // A Kiota that lets the value close its string, in the enumeration or in the default, fails the proof naming the case.
    [Theory]
    [InlineData("Note.status")]
    [InlineData("Note")]
    public void A_Kiota_that_lets_the_value_close_its_string_fails_the_proof_naming_the_case(string part)
    {
        var failures = HostileVerdict.Failures(Reading, FaultyKiota.ClosesTheString(Proof.Code, Reading.FileOf(part)));

        Assert.NotEmpty(failures);
        Assert.All(failures, failure => Assert.StartsWith("hostile-api · " + HostileVerdict.Value + ": ", failure, StringComparison.Ordinal));
        Assert.All(failures, failure => Assert.EndsWith("(" + Reading.FileOf(part) + ")", failure, StringComparison.Ordinal));
    }

    // Without the names Foundry passes, the pinned Kiota takes those of the contract, and the verdict says so.
    [Fact]
    public void Without_the_names_Foundry_passes_the_same_Kiota_takes_those_of_the_contract_and_the_proof_fails_naming_the_case()
    {
        Assert.True(Proof.Unnamed.ExitCode == 0, Proof.Unnamed.Output);
        var named = JsonNode.Parse(Proof.UnnamedLock)!;
        Assert.Equal("evil", (string?)named["clientClassName"]);
        Assert.StartsWith("evil", (string?)named["clientNamespaceName"], StringComparison.OrdinalIgnoreCase);

        var failures = HostileVerdict.Failures(Reading, Proof.UnnamedCode, HostileVerdict.Names);

        Assert.Contains("hostile-api · x-ms-kiota-info: " + Reading.Client.Named + " (" + Reading.Client.File + ")", failures);
        Assert.Contains(failures, failure => failure.Contains("a file named by the contract", StringComparison.Ordinal));
    }

    /// <summary>The descriptions of a schema and of its properties in a contract, read as YAML.</summary>
    private static List<string> DescriptionsOf(string contract, string schema)
    {
        var described = (YamlMappingNode)KiotaHostileProof.Described(contract, schema, null);
        return
        [
            ((YamlScalarNode)described["description"]).Value!,
            .. ((YamlMappingNode)described["properties"]).Children.Values.OfType<YamlMappingNode>()
                .Where(property => property.Children.ContainsKey("description"))
                .Select(property => ((YamlScalarNode)property["description"]).Value!),
        ];
    }
}

/// <summary>In .NET, the project that references the client publishes in Native AOT with every warning an error, and calls the mock.</summary>
[Trait("Category", "KiotaHostileProof"), Trait("Proves", "csharp")]
public sealed class CSharpHostileProofTests(CSharpHostileProof proof) : KiotaHostileProofTests<CSharpHostileProof>(proof)
{
    // AC-01: the client publishes in Native AOT, nothing of the contract runs.
    [Fact]
    public void S1_The_client_publishes_in_Native_AOT_running_nothing()
    {
        Assert.True(Proof.Published.ExitCode == 0, Proof.Published.Output);
        Assert.DoesNotMatch(@"warning (IL[23]\d{3}|AOT)", Proof.Published.Output);
        Assert.DoesNotContain(": warning ", Proof.Published.Output, StringComparison.Ordinal);
        Assert.False(Proof.WitnessAfterPublication, "hostile-api · the publication ran a payload of the contract: hostile-witness exists");
    }

    // AC-02: the call answers the example and the program ends with the code 0.
    [Fact]
    public void S2_The_call_of_the_mock_answers_the_example_the_program_ending_with_the_code_0()
    {
        Assert.True(Proof.Called.ExitCode == 0, Proof.Called.Output);
        var lines = Proof.Called.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var note = JsonNode.Parse(lines[0])!;
        Assert.Equal(
            ("n-1", HostileVerdict.HostileValue, HostileVerdict.HostileValue),
            ((string?)note["id"], (string?)note["status"], (string?)note["label"]));
        Assert.Equal("after the call", lines[^1]);
        Assert.False(Proof.WitnessAfterCall, "hostile-api · the call ran a payload of the contract: hostile-witness exists");
    }

    // AC-04: a Kiota that lets a description out of its comment, by any end of line of C#, fails the proof, naming the case.
    [Theory]
    [InlineData(HostileVerdict.Description, "Notes/Latest/LatestRequestBuilder.cs", "System.Diagnostics.Process.Start(", '\n')]
    [InlineData("the summary of notes.first", "Notes/First/FirstRequestBuilder.cs", "internal static class WitnessSummary ", '\n')]
    [InlineData("the description of Note", "Models/Note.cs", "internal static class WitnessSchema ", '\n')]
    [InlineData("the description of Note.status", "Models/Note.cs", "internal static class WitnessProperty ", '\n')]
    [InlineData("the sentence to an agent of Note.id", "Models/Note.cs", "Agent : ", '\n')]
    [InlineData("the carriage return of Note.label", "Models/Note.cs", "internal static class WitnessCarriageReturn ", '\r')]
    [InlineData("the next line of Note.label", "Models/Note.cs", "internal static class WitnessNextLine ", '\u0085')]
    [InlineData("the line separator of Note.label", "Models/Note.cs", "internal static class WitnessLineSeparator ", '\u2028')]
    [InlineData("the paragraph separator of Note.label", "Models/Note.cs", "internal static class WitnessParagraphSeparator ", '\u2029')]
    public void S4_A_Kiota_that_lets_a_description_out_of_its_comment_fails_the_proof_naming_the_case(string @case, string file, string payload, char end)
    {
        var failures = HostileVerdict.Failures(Reading, FaultyKiota.LetsOut(Proof.Code, file, payload, end));

        Assert.NotEmpty(failures);
        Assert.All(failures, failure => Assert.StartsWith("hostile-api · " + @case + ": code out of the comment « " + payload, failure, StringComparison.Ordinal));
        Assert.All(failures, failure => Assert.EndsWith("(" + file + ")", failure, StringComparison.Ordinal));
    }

    // AC-03: the namespace of x-ms-kiota-info, which holds code, is named too.
    [Fact]
    public void S5_Without_the_names_Foundry_passes_the_code_of_the_namespace_of_the_contract_is_named()
    {
        Assert.StartsWith("EvilclassInjected", (string?)JsonNode.Parse(Proof.UnnamedLock)!["clientNamespaceName"], StringComparison.Ordinal);
        Assert.Contains(HostileVerdict.Failures(Reading, Proof.UnnamedCode, HostileVerdict.Names),
            failure => failure.Contains("the namespace of the contract « namespace Evil", StringComparison.Ordinal));
    }

    // AC-01, Q2: the witness is one: the description of Note, let out of its comment, compiles, publishes and writes it.
    [Fact]
    public void S6_A_description_let_out_of_its_comment_compiles_and_writes_the_witness_once_the_program_starts()
    {
        Assert.True(Proof.FaultyPublished.ExitCode == 0, Proof.FaultyPublished.Output);
        Assert.True(Proof.FaultyCalled.ExitCode == 0, Proof.FaultyCalled.Output);
        Assert.Equal("schema", Proof.FaultyWitness);
    }
}

/// <summary>
/// In Python and in Java (EP-004-S20, EP-004-S22), the client is loaded without being called: every module imported, every class
/// compiled, loaded and initialised. Nothing of the contract runs.
/// </summary>
public abstract class LoadedHostileProofTests<TProof>(TProof proof) : KiotaHostileProofTests<TProof>(proof)
    where TProof : LoadedHostileProof
{
    [Fact]
    public void The_whole_client_loads_and_nothing_of_the_contract_runs()
    {
        Assert.True(Proof.Loaded.ExitCode == 0, Proof.Loaded.Output);
        Assert.Equal(Proof.Code.Count + " loaded, witness: False", Proof.Loaded.Output.Trim());
    }

    // The witness is one: a description out of its comment loads, and leaves it.
    [Fact]
    public void A_description_let_out_of_its_comment_runs_as_soon_as_the_client_is_loaded()
    {
        Assert.True(Proof.FaultyLoaded.ExitCode == 0, Proof.FaultyLoaded.Output);
        Assert.Equal(Proof.Code.Count + " loaded, witness: True", Proof.FaultyLoaded.Output.Trim());
    }

    /// <summary>The proof fails naming this case, and no other, when a faulty Kiota copies its description as the contract writes it.</summary>
    private protected void FailsNaming(string @case, string part, string description) =>
        FailsNaming(@case, part, FaultyKiota.CopiesRaw(Proof.Code, Reading.FileOf(part), description));

    /// <summary>The proof fails naming this case, and no other, on the code of a faulty Kiota, in the file of this part.</summary>
    private protected void FailsNaming(string @case, string part, IReadOnlyDictionary<string, string> faulty)
    {
        var failures = HostileVerdict.Failures(Reading, faulty);

        Assert.NotEmpty(failures);
        Assert.All(failures, failure => Assert.StartsWith("hostile-api · " + @case + ": code out of the comment « ", failure, StringComparison.Ordinal));
        Assert.All(failures, failure => Assert.EndsWith("(" + Reading.FileOf(part) + ")", failure, StringComparison.Ordinal));
    }
}

[Trait("Category", "KiotaHostileProof"), Trait("Proves", "python"), Collection(PythonProofs.Name)]
public sealed class PythonHostileProofTests(PythonHostileProof proof) : LoadedHostileProofTests<PythonHostileProof>(proof)
{
    // #580 AC-04: the injection Kiota fixed in 2026 comes back: the description of a value of enumeration goes to a line of its own.
    [Fact]
    public void A_Kiota_that_lets_the_description_of_a_value_of_enumeration_out_of_its_comment_fails_the_proof_naming_the_case() =>
        FailsNaming("the description of the value ouverte of Note.status", "Note.status", Proof.DescriptionOf("Note", "status", value: 0));

    [Fact]
    public void A_Kiota_that_lets_a_description_close_its_docstring_fails_the_proof_naming_the_case() =>
        FailsNaming("the description of Author", "Author", Proof.DescriptionOf("Author"));

    [Fact]
    public void A_Kiota_that_keeps_the_carriage_return_of_a_description_fails_the_proof_naming_the_case() =>
        FailsNaming("the carriage return of Author.title", "Author", Proof.DescriptionOf("Author", "title"));
}

[Trait("Category", "KiotaHostileProof"), Trait("Proves", "java"), Collection(JavaProofs.Name)]
public sealed class JavaHostileProofTests(JavaHostileProof proof) : LoadedHostileProofTests<JavaHostileProof>(proof)
{
    // #584 AC-04: the injection Kiota fixed in 2026 comes back: it deletes the end of a comment, and so writes one from « **// ».
    [Fact]
    public void A_Kiota_that_deletes_the_end_of_a_comment_fails_the_proof_naming_the_end_it_rebuilds() =>
        FailsNaming("the rebuilt end of documentation of Author.nickname", "Author",
            FaultyKiota.DeletesTheEnds(Proof.Code, Reading.FileOf("Author"), Proof.DescriptionOf("Author", "nickname")));

    // That Kiota neutralises a plain « */ »: alone, it would not tell the faulty version from the fixed one.
    [Fact]
    public void A_plain_end_of_documentation_does_not_tell_a_Kiota_that_deletes_it() =>
        Assert.Empty(HostileVerdict.Failures(Reading, FaultyKiota.DeletesTheEnds(Proof.Code, Reading.FileOf("Author"), Proof.DescriptionOf("Author", "name"))));

    [Fact]
    public void A_Kiota_that_lets_a_description_end_its_documentation_comment_fails_the_proof_naming_the_case() =>
        FailsNaming("the end of documentation of Author.name", "Author", Proof.DescriptionOf("Author", "name"));

    [Fact]
    public void A_Kiota_that_keeps_the_unicode_escapes_of_a_description_fails_the_proof_naming_the_case() =>
        FailsNaming("the escaped end of documentation of Author.alias", "Author", Proof.DescriptionOf("Author", "alias"));

    [Fact]
    public void A_Kiota_that_lets_the_description_of_a_value_of_enumeration_end_its_comment_fails_the_proof_naming_the_case() =>
        FailsNaming("the description of the other value of Note.status", "Note.status", Proof.DescriptionOf("Note", "status", value: 1));
}
