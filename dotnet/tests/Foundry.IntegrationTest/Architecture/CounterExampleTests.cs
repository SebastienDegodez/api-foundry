using System.Xml.Linq;

namespace Foundry.IntegrationTest.Architecture;

/// <summary>
/// Each rule of <see cref="ArchitectureTests"/> run on fixture types that break it: a rule that cannot fail proves
/// nothing. A fixture type must appear in the violations the rule returns.
/// </summary>
public sealed class CounterExampleTests
{
    private const string Fixtures = "Foundry.IntegrationTest.Architecture.Fixtures";

    private static readonly System.Reflection.Assembly Here = typeof(CounterExampleTests).Assembly;

    private static readonly Layer Domain = new(Here, Fixtures + ".Domain");
    private static readonly Layer Application = new(Here, Fixtures + ".Application");
    private static readonly Layer Infrastructure = new(Here, Fixtures + ".Infrastructure");

    private static readonly string[] OuterThanApplication = [Fixtures + ".Infrastructure", Fixtures + ".EntryPoint"];

    // ----- Project references -----

    [Fact]
    public void Project_rule_fails_on_a_reference_beyond_the_inner_neighbour()
    {
        var project = XDocument.Parse("""
            <Project><ItemGroup>
              <ProjectReference Include="../Foundry.Application/Foundry.Application.csproj" />
              <ProjectReference Include="..\Foundry.Domain\Foundry.Domain.csproj" />
            </ItemGroup></Project>
            """);

        Assert.Equal(["Foundry.Domain"], Rules.ReferenceMismatch(project, "Foundry.Application"));
    }

    [Fact]
    public void Project_rule_does_not_count_a_Roslyn_analyzer_as_a_reference()
    {
        var project = XDocument.Parse("""
            <Project><ItemGroup>
              <ProjectReference Include="../Foundry.Analyzers/Foundry.Analyzers.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
            </ItemGroup></Project>
            """);

        Assert.Empty(Rules.ReferenceMismatch(project));
    }

    [Fact]
    public void Project_rule_fails_on_a_missing_inner_reference()
    {
        var project = XDocument.Parse("<Project />");

        Assert.Equal(["missing Foundry.Application"], Rules.ReferenceMismatch(project, "Foundry.Application"));
    }

    // ----- Allow-list -----

    [Theory]
    [InlineData("DomainReachingApplication")]
    [InlineData("DomainReachingFramework")]
    public void Domain_allow_list_fails_on(string type) =>
        Assert.Contains(Fixtures + ".Domain." + type, Rules.DependsOnlyOn(Domain));

    [Theory]
    [InlineData("ApplicationReachingInfrastructure")]
    [InlineData("ApplicationReachingEntryPoint")]
    [InlineData("ApplicationReachingAspNetCore")]
    [InlineData("ApplicationReachingExtensions")]
    public void Application_allow_list_fails_on(string type) =>
        Assert.Contains(Fixtures + ".Application." + type, Rules.DependsOnlyOn(Application, Fixtures + ".Domain"));

    // ----- Reasons -----

    [Theory]
    [InlineData("DomainReachingApplication")]
    [InlineData("DomainReachingFramework")]
    [InlineData("DomainDoingIo")]
    [InlineData("DomainCallingTheNetwork")]
    public void Domain_reasons_fail_on(string type) =>
        Assert.Contains(Fixtures + ".Domain." + type,
            Rules.DependsOnNone(Domain, [Fixtures + ".Application", "Microsoft", .. Rules.Technical]));

    [Theory]
    [InlineData("ApplicationReachingInfrastructure")]
    [InlineData("ApplicationReachingEntryPoint")]
    [InlineData("ApplicationReachingAspNetCore")]
    [InlineData("ApplicationReachingExtensions")]
    [InlineData("ApplicationCallingHttp")]
    [InlineData("ApplicationReadingAStream")]
    public void Application_reasons_fail_on(string type) =>
        Assert.Contains(Fixtures + ".Application." + type,
            Rules.DependsOnNone(Application, [.. OuterThanApplication, "Microsoft.AspNetCore", "Microsoft.Extensions", .. Rules.Technical]));

    [Fact]
    public void Infrastructure_rule_fails_on_an_adapter_that_uses_an_entry_point() =>
        Assert.Contains(Fixtures + ".Infrastructure.InfrastructureReachingEntryPoint",
            Rules.DependsOnNone(Infrastructure, Fixtures + ".EntryPoint"));

    [Fact]
    public void Cli_rule_fails_on_a_command_line_that_uses_another_entry_point() =>
        Assert.Contains(Fixtures + ".Cli.CommandLineReachingAnotherEntryPoint",
            Rules.DependsOnNone(new Layer(Here, Fixtures + ".Cli"), Fixtures + ".EntryPoint"));

    [Fact]
    public void Feature_rule_fails_on_a_feature_that_uses_another_one()
    {
        var violations = Rules.FeaturesAreIndependent(new Layer(Here, Fixtures + ".Features"), Fixtures + ".Features.");

        Assert.Contains(Fixtures + ".Features.Alpha.UsesBeta", violations);
    }

    // ----- Draws and text -----

    [Theory]
    [InlineData("DrawingWithRandom")]
    [InlineData("DrawingWithTheCryptographicGenerator")]
    public void Draw_rule_fails_on(string type) =>
        Assert.Contains(Fixtures + ".Domain." + type, Rules.DependsOnNone(Domain, Rules.Draws));

    [Theory]
    [InlineData("PickingAMessage")]
    [InlineData("HoldingACompositeFormat")]
    public void Text_rule_fails_on_a_type_that_depends_on(string type) =>
        Assert.Contains(Fixtures + ".Domain." + type, Rules.DependsOnNone(Domain, Rules.TextFormatting));

    [Fact]
    public void Text_rule_fails_on_a_type_that_calls_string_Format() =>
        Assert.Contains(Fixtures + ".Domain.FormattingAText", Rules.CallsNoStringFormat(Domain));

    // ----- Style -----

    [Fact]
    public void Sealed_rule_fails_on_a_class_anyone_can_extend() =>
        Assert.Contains(Fixtures + ".Domain.UnsealedDomainClass", Rules.ClassesAreSealed(Domain));

    [Theory]
    [InlineData("AbbreviatedField")]
    [InlineData("AbbreviatedMethod")]
    [InlineData("OrderMgr")]
    public void Abbreviation_rule_fails_on(string type) =>
        Assert.Contains(Fixtures + ".Domain." + type, Rules.UsesNoAbbreviation(Domain));

    [Fact]
    public void Abbreviation_rule_spares_a_clean_type() =>
        Assert.DoesNotContain(Fixtures + ".Domain.FormattingAText", Rules.UsesNoAbbreviation(Domain));
}
