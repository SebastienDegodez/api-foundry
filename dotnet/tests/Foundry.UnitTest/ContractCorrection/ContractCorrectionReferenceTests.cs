using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCorrection;

namespace Foundry.UnitTest.ContractCorrection;

/// <summary>
/// Ports ContractCorrectionReferenceTest.java: the acceptance criteria of the minimal patch (E1.9, E1.15), line by
/// line, with the real outline reader, the ruleset <c>foundry v1</c>, the domain's corrections and the YAML editor, on
/// the reference contract <c>reference/order-api-1.3-correction/openapi.yaml</c>: every line before and after the
/// correction is compared. The expected text is the Java one, <c>openapi.corrected.yaml</c>.
/// </summary>
public sealed class ContractCorrectionReferenceTests
{
    private const string Adress = "#/components/schemas/Adress";
    private const string Address = "#/components/schemas/Address";

    private readonly YamlContractOutlines outlines = new();
    private readonly YamlContractEditor editor = new();

    // AC-01 — Patch minimal (FR-109, FR-115): only the line of the reference
    [Fact]
    public void AC01_the_misspelt_reference_is_corrected_on_its_own_line()
    {
        var original = WithLine(Read("openapi.corrected.yaml"), 24, line => line.Replace(Address, Adress, StringComparison.Ordinal));

        var corrected = Corrected(original);

        var before = Lines(original);
        var after = Lines(corrected);
        Assert.Equal(before.Count, after.Count);
        Assert.Equal([24], Enumerable.Range(0, before.Count).Where(index => before[index] != after[index]).Select(index => index + 1));
        Assert.Equal("                  $ref: '#/components/schemas/Address' # where the parcel goes", after[23]);
    }

    // AC-02 — Commentaires conservés (FR-115): one block added, every comment kept
    [Fact]
    public void AC02_the_added_error_response_keeps_every_comment()
    {
        var original = WithLine(Read("openapi.yaml"), 24, line => line.Replace(Adress, Address, StringComparison.Ordinal));

        var corrected = Corrected(original);

        var after = Lines(corrected).ToList();
        Assert.Equal(["        '400':", "          description: Bad request"], after.GetRange(36, 2));
        after.RemoveRange(36, 2);
        Assert.Equal(Lines(original), after);
        Assert.Equal(Comments(original), Comments(corrected));
    }

    // AC-03 — Extensions et références conservées (FR-115)
    [Fact]
    public void AC03_extensions_and_references_are_unchanged()
    {
        var original = Read("openapi.yaml");

        var corrected = Corrected(original);

        Assert.Equal(Read("openapi.corrected.yaml"), corrected);
        var kept = Lines(original)
            .Where(line => line.Contains("x-microcks", StringComparison.Ordinal) || line.Contains("delay: 200", StringComparison.Ordinal) || line.Contains("$ref", StringComparison.Ordinal))
            .Where(line => !line.Contains(Adress, StringComparison.Ordinal))
            .ToList();
        Assert.Equal(8, kept.Count);
        Assert.Equal(kept, Lines(corrected).Where(kept.Contains));
    }

    private string Corrected(string original)
    {
        var outline = outlines.Outline(original);
        var plan = new ContractCorrector(outline).Plan(Ruleset.Foundry().Audit(outline).Findings);
        var edited = editor.Edit(original, plan.Edits());
        Assert.Empty(edited.Refused);
        Assert.Equal(plan.Values.Count, plan.Values.Count(correction => correction.Corrected()));
        return edited.Revised;
    }

    private static List<string> Lines(string text) => [.. Foundry.Domain.SharedKernel.PlainText.Lines(text)];

    private static List<string> Comments(string text) =>
        [.. Lines(text).Where(line => line.Contains('#', StringComparison.Ordinal) && !line.Contains("$ref", StringComparison.Ordinal))];

    private static string WithLine(string text, int line, Func<string, string> change)
    {
        var lines = Lines(text);
        lines[line - 1] = change(lines[line - 1]);
        return string.Join("\n", lines) + "\n";
    }

    private static string Read(string file) => Foundry.UnitTest.ContractCompatibility.ContractReferences.Read(Foundry.UnitTest.ContractCompatibility.ContractReferences.OrderApiCorrection, file);
}
