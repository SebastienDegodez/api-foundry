using Foundry.Application.Proposal;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// .NET only: Proposal reads the technique of a review item from its code (<see cref="TechniqueCode"/>), Test design owns
/// the techniques (<see cref="Technique.Values"/>). A technique Test design adds must be classified here before the
/// operation coverage reads it, so that an error technique is never counted as a nominal one, or as nothing, silently.
/// </summary>
public sealed class TechniqueCodeTests
{
    private const string NominalKind = "nominal";
    private const string ErrorKind = "error";
    private const string OtherKind = "other";

    private static readonly Dictionary<string, string> Kinds = new(StringComparer.Ordinal)
    {
        ["nominal"] = NominalKind,
        ["declared-error"] = ErrorKind,
        ["constraint-negative"] = ErrorKind,
        ["boundary-values"] = OtherKind,
        ["equivalence-partitions"] = OtherKind,
        ["gherkin"] = OtherKind,
        ["traffic"] = OtherKind,
        ["state-transitions"] = OtherKind,
        ["arazzo"] = OtherKind,
    };

    [Fact]
    public void EveryTechniqueOfTestDesignIsClassified() =>
        Assert.Equal(Kinds.Keys.Order(StringComparer.Ordinal), Technique.Values.Select(technique => technique.Text).Order(StringComparer.Ordinal));

    [Fact]
    public void EachTechniqueCodeIsNominalAnErrorOrNeither()
    {
        foreach (var (code, kind) in Kinds)
        {
            var technique = new TechniqueCode(code);
            Assert.True(technique.IsNominal() == (kind == NominalKind), code);
            Assert.True(technique.AnswersError() == (kind == ErrorKind), code);
        }
    }
}
