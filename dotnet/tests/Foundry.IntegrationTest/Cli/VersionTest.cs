namespace Foundry.IntegrationTest.Cli;

public sealed class VersionTest
{
    [Fact]
    public void Prints_the_version_and_succeeds()
    {
        var original = Console.Out;
        using var output = new StringWriter();
        Console.SetOut(output);
        try
        {
            var code = global::Foundry.Cli.Program.Main(["--version"]);

            Assert.Equal(0, code);
            Assert.False(string.IsNullOrWhiteSpace(output.ToString()));
        }
        finally
        {
            Console.SetOut(original);
        }
    }

    [Fact]
    public void Refuses_an_unknown_command_with_usage()
    {
        var original = Console.Error;
        using var error = new StringWriter();
        Console.SetError(error);
        try
        {
            var code = global::Foundry.Cli.Program.Main(["unknown"]);

            Assert.Equal(2, code);
            Assert.StartsWith("Usage: foundry", error.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            Console.SetError(original);
        }
    }
}
