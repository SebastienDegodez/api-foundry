namespace Foundry.Cli.Tests;

public sealed class VersionTest
{
    [Fact]
    public void Prints_the_version_and_succeeds()
    {
        using var output = new StringWriter();
        Console.SetOut(output);

        var code = Program.Main(["--version"]);

        Assert.Equal(0, code);
        Assert.False(string.IsNullOrWhiteSpace(output.ToString()));
    }

    [Fact]
    public void Refuses_an_unknown_command_with_usage()
    {
        using var error = new StringWriter();
        Console.SetError(error);

        var code = Program.Main(["unknown"]);

        Assert.Equal(2, code);
        Assert.StartsWith("Usage: foundry", error.ToString(), StringComparison.Ordinal);
    }
}
