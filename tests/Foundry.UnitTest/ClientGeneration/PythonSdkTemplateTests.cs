using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The model of the Python project of an SDK repository (P4.10) written for a hostile contract, as <see cref="DotnetSdkTemplateTests"/> for the .NET one: a title that
/// reads as the declaration of an encoding, which Python obeys in the first two lines of a module, a line break and a quote. That Python runs these files is proven
/// with Kiota by PythonSdkRepositoryProofTests.
/// </summary>
public sealed class PythonSdkTemplateTests
{
    private const string Title = "Hostile coding: utf-7\" +AAo-import os\n\\ it";

    private static readonly SdkFiles Files = SdkTemplate.CreatedOnce(
        new SdkTemplate(SdkProject.Of(new SdkTarget(new ApiName(Title), ClientLanguage.Python)), new SdkContract(ApiIdentity.Of(Title, "1.0\"\n<v>"), "openapi: 3.0.3"), new PinnedKiota(), new SdkRegenerationSettings(null, "1.2.3")),
        Forge.GitHub);

    [Fact]
    public void The_contract_writes_nothing_in_the_first_two_lines_of_a_module() =>
        Assert.All(Files.All.Where(file => file.Path.EndsWith(".py", StringComparison.Ordinal)), module =>
            Assert.All(module.Content.Split('\n').Take(2), line => Assert.DoesNotContain("coding", line, StringComparison.Ordinal)));

    [Fact]
    public void A_hostile_title_stays_on_one_line_in_the_project()
    {
        var project = Assert.Single(Files.All, file => file.Path == "pyproject.toml").Content;

        Assert.Contains("\ndescription = \"The Python client of Hostile coding: utf-7\\\" +AAo-import os \\\\ it, written by Kiota.\"\n", project, StringComparison.Ordinal);
    }
}
