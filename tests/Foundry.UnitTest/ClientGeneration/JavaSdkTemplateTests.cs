using System.Xml.Linq;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The model of the Java project of an SDK repository (P4.10) written for a hostile contract, as <see cref="DotnetSdkTemplateTests"/> for the .NET one: a title with
/// a Unicode escape that ends the line, which Java reads before anything else, in a comment too, a quote, a line break and the end of an XML comment; and an
/// example too long for a text of Java. That Maven compiles these files is proven with Kiota by JavaSdkRepositoryProofTests.
/// </summary>
public sealed class JavaSdkTemplateTests
{
    private const string Title = "Hostile\\u000a static { evil(); } \"\n--> it";

    [Fact]
    public void No_backslash_of_the_title_is_read_as_a_Unicode_escape()
    {
        var test = Of("src/test/java/hostileu000astaticevilit/client/MockTest.java", "openapi: 3.0.3");

        Assert.Contains("// The client of Hostile\\\\u000a static { evil(); } \" --> it 1.0 against its mock", test, StringComparison.Ordinal);
        Assert.Contains("\"/rest/Hostile\\\\u000a static { evil(); } \\\"\\012--> it/1.0\"", test, StringComparison.Ordinal);
    }

    [Fact]
    public void The_project_is_XML_whatever_the_title()
    {
        var project = XDocument.Parse(Of("pom.xml", "openapi: 3.0.3")).Root!;

        Assert.Equal("The Java client of " + Title.Replace('\n', ' ') + ", written by Kiota.", project.Element(project.Name.Namespace + "description")?.Value);
    }

    [Theory]
    [InlineData('a', 30_000, true)]
    [InlineData('a', 41_000, false)]
    [InlineData('é', 30_000, false)]
    public void An_example_Java_cannot_hold_in_a_text_is_not_called(char letter, int length, bool called)
    {
        var contract = $$"""
            openapi: 3.0.3
            paths:
              /items:
                get:
                  operationId: items.list
                  responses:
                    "200":
                      content:
                        application/json:
                          schema: { $ref: "#/components/schemas/Item" }
                          examples: { nominal: { value: { label: {{new string(letter, length)}} } } }
            components:
              schemas:
                Item: { type: object, properties: { label: { type: string } } }
            """;

        Assert.Equal(called, Of("MockTest.java", contract).Contains("answersTheExampleOfItemsList", StringComparison.Ordinal));
    }

    private static string Of(string file, string contract) => Assert.Single(SdkTemplate.CreatedOnce(
        new SdkTemplate(SdkProject.Of(new SdkTarget(new ApiName(Title), ClientLanguage.Java)), new SdkContract(ApiIdentity.Of(Title, "1.0"), contract), new PinnedKiota(), new SdkRegenerationSettings(null, "1.2.3")),
        Forge.GitHub).All, written => written.Path.EndsWith(file, StringComparison.Ordinal)).Content;
}
