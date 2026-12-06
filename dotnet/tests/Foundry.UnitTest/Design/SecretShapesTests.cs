using System.Text.RegularExpressions;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The secret shapes a divergence withholds are those of the delivery checks (E1.10): the contexts share no code, so the
/// expressions are pinned equal, literal by literal, to those of <c>Proposal.SecretKind</c>. Port of
/// SecretShapesTest.java, which reads the Java sources: this one reads the C# ones.
/// </summary>
public sealed partial class SecretShapesTests
{
    [Fact]
    public void TheShapesAreThoseOfTheDeliveryChecks()
    {
        var shapes = Expressions(Source("SecretShapes.cs"));

        Assert.True(shapes.Count >= 12, "the shapes and the placeholder: " + string.Join(", ", shapes));
        Assert.Equal(Expressions(Source("SecretKind.cs")), shapes);
    }

    private static string Source(string file)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(directory.FullName, "dotnet", "src", "Foundry.Domain")))
        {
            directory = directory.Parent ?? throw new InvalidOperationException("The repository root is not above the test assembly");
        }

        return Directory.GetFiles(Path.Combine(directory.FullName, "dotnet", "src", "Foundry.Domain"), file, SearchOption.AllDirectories).Single();
    }

    private static List<string> Expressions(string source) =>
        [.. Literal().Matches(File.ReadAllText(source))
            .Select(found => found.Groups["raw"].Success ? found.Groups["raw"].Value : found.Groups["verbatim"].Value)
            .Where(literal => literal.Contains("(?<value>", StringComparison.Ordinal) || literal.Contains("(?i)<", StringComparison.Ordinal))];

    [GeneratedRegex("\"\"\"(?<raw>.*?)\"\"\"|@\"(?<verbatim>(?:[^\"]|\"\")*)\"", RegexOptions.Singleline)]
    private static partial Regex Literal();
}
